using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Extensions;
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

        // Validate account kind and destination amount against account currency
        // (the request validator ensures exactly one of the accounts is set)
        var account = sourceAccount ?? destinationAccount!;
        if (account.IsLoan())
        {
            var label = sourceAccount is not null ? "Source" : "Destination";
            throw new InvalidOperationException($"{label} account for external flow cannot be a loan account.");
        }

        if (account.IsInMainCurrency() && request.DestinationAmount.HasValue)
        {
            throw new InvalidOperationException("DestinationAmount must be empty when external-flow account is in PLN.");
        }

        if (!account.IsInMainCurrency() && !request.DestinationAmount.HasValue)
        {
            throw new InvalidOperationException("DestinationAmount is required when external-flow account currency differs from PLN.");
        }

        // Build operation entries
        var entries = BuildEntries(request.SourceAccountId, request.DestinationAccountId, request.Amount, request.DestinationAmount);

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

        return (
            new List<InternalOperationEntry>
            {
                new()
                {
                    AccountId = sourceAccountId!.Value,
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

    private static int GetNextOperationId(IReadOnlyCollection<Operation> operations) => operations.Count == 0
            ? 1
            : operations.Max(item => item.Id) + 1;
}
