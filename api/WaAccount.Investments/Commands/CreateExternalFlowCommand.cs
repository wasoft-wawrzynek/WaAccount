using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
using WaAccount.Investments.Services;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Commands;

public record CreateExternalFlowCommand(string UserId, ExternalFlowOperationRequest Request) : IRequest<int>;

public class CreateExternalFlowCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    ILogger<CreateExternalFlowCommandHandler> logger)
    : IRequestHandler<CreateExternalFlowCommand, int>
{
    public async Task<int> Handle(CreateExternalFlowCommand command, CancellationToken cancellationToken)
    {
        var (userId, request) = command;

        // Normalize input
        var operationDate = NormalizeHelper.NormalizeDate(request.Date);
        var operationNotes = NormalizeHelper.NormalizeNotes(request.Notes);

        // Load accounts (the full list is also needed for ledger validation)
        var allAccounts = await accountRepository.GetByUserIdAsync(userId, includeInactive: true, cancellationToken);

        var sourceAccount = request.SourceAccountId is { } sourceAccountId
            ? allAccounts.Find(item => item.Id == sourceAccountId)
                ?? throw new InvalidOperationException($"Source account {sourceAccountId} not found.")
            : null;
        var destinationAccount = request.DestinationAccountId is { } destinationAccountId
            ? allAccounts.Find(item => item.Id == destinationAccountId)
                ?? throw new InvalidOperationException($"Destination account {destinationAccountId} not found.")
            : null;

        // Validate accounts are active
        if (sourceAccount is { IsActive: false })
        {
            throw new InvalidOperationException($"Cannot use archived source account {sourceAccount.Id}.");
        }

        if (destinationAccount is { IsActive: false })
        {
            throw new InvalidOperationException($"Cannot use archived destination account {destinationAccount.Id}.");
        }

        // Validate account kinds
        AccountValidationHelper.ValidateExternalFlowAccounts(sourceAccount, destinationAccount, request.DestinationAmount);

        // Build operation entries
        var account = sourceAccount ?? destinationAccount;
        var isMainCurrency = InvestmentsCurrency.IsMainCurrencyCode(account?.CurrencyCode);
        var resolvedDestinationAmount = isMainCurrency ? null : request.DestinationAmount;
        var entries = BuildEntries(request.SourceAccountId, request.DestinationAccountId, request.Amount, resolvedDestinationAmount);

        // Load existing operations
        var existingOperations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);

        var nextOperationId = GetNextOperationId(existingOperations);
        var createdAt = DateTime.UtcNow;

        // Simulate operation to validate ledger
        var simulatedOperation = new Operation
        {
            Id = nextOperationId,
            UserId = userId,
            Type = DbOperationType.ExternalFlow,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = createdAt,
            InternalOperationEntries = [.. entries.InternalEntries],
            ExternalOperationEntries = [.. entries.ExternalEntries]
        };

        // Validate the ledger after the write: other market valuations are rebalanced to keep their values,
        // then the replay throws if any ledger rule is broken
        List<Operation> operationsAfter = [.. existingOperations, simulatedOperation];
        var valuationUpdates = MarketValuationRebalancer.Rebalance(existingOperations, operationsAfter, writtenOperationId: simulatedOperation.Id);
        LedgerState.Build(MarketValuationRebalancer.Apply(operationsAfter, valuationUpdates), allAccounts);

        // Create and persist operation
        var operationToSave = new Operation
        {
            UserId = userId,
            Type = DbOperationType.ExternalFlow,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = createdAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries
        };

        var savedOperation = await operationRepository.AddAsync(operationToSave, valuationUpdates, cancellationToken);

        logger.LogInformation(
            "Created external-flow operation {OperationId} for user {UserId}.",
            savedOperation.Id,
            userId);

        return savedOperation.Id;
    }

    private static (List<InternalOperationEntry> InternalEntries, List<ExternalOperationEntry> ExternalEntries) BuildEntries(
        int? sourceAccountId,
        int? destinationAccountId,
        decimal amount,
        decimal? destinationAmount)
    {
        if (destinationAccountId.HasValue)
        {
            return (
                new List<InternalOperationEntry>
                {
                    new()
                    {
                        AccountId = destinationAccountId.Value,
                        Amount = destinationAmount ?? amount,
                    }
                },
                new List<ExternalOperationEntry>
                {
                    new()
                    {
                        Amount = amount,
                        CurrencyCode = InvestmentsCurrency.MainCurrencyCode,
                    }
                }
            );
        }

        if (sourceAccountId.HasValue)
        {
            return (
                new List<InternalOperationEntry>
                {
                    new()
                    {
                        AccountId = sourceAccountId.Value,
                        Amount = -(destinationAmount ?? amount),
                    }
                },
                new List<ExternalOperationEntry>
                {
                    new()
                    {
                        Amount = -amount,
                        CurrencyCode = InvestmentsCurrency.MainCurrencyCode,
                    }
                }
            );
        }

        throw new InvalidOperationException("External flow requires source or destination account.");
    }

    private static int GetNextOperationId(IReadOnlyCollection<Operation> operations) => operations.Count == 0
            ? 1
            : operations.Max(item => item.Id) + 1;
}
