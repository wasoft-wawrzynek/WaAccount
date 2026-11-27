using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
using WaAccount.Investments.Services;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Commands;

public record UpdateExternalFlowCommand(int OperationId, string UserId, ExternalFlowOperationRequest Request) : IRequest;

public class UpdateExternalFlowCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    ILogger<UpdateExternalFlowCommandHandler> logger)
    : IRequestHandler<UpdateExternalFlowCommand>
{
    public async Task Handle(UpdateExternalFlowCommand command, CancellationToken cancellationToken)
    {
        var (operationId, userId, request) = command;

        // Get existing operation
        var existingOperation = await operationRepository.GetByIdAsync(operationId, userId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {operationId} not found.");

        OperationTypeGuard.EnsureType(existingOperation, DbOperationType.ExternalFlow);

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

        // Simulate updated operation to validate ledger
        var simulatedOperation = new Operation
        {
            Id = operationId,
            UserId = userId,
            Type = DbOperationType.ExternalFlow,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = existingOperation.CreatedAt,
            InternalOperationEntries = [.. entries.InternalEntries],
            ExternalOperationEntries = [.. entries.ExternalEntries]
        };

        // Validate the ledger after the write: other market valuations are rebalanced to keep their values,
        // then the replay throws if any ledger rule is broken
        var operationsAfter = existingOperations
            .Where(item => item.Id != operationId)
            .Append(simulatedOperation)
            .ToList();
        var valuationUpdates = MarketValuationRebalancer.Rebalance(existingOperations, operationsAfter, writtenOperationId: operationId);
        LedgerState.Build(MarketValuationRebalancer.Apply(operationsAfter, valuationUpdates), allAccounts);

        // Update operation
        var operationToUpdate = new Operation
        {
            Id = operationId,
            UserId = userId,
            Type = DbOperationType.ExternalFlow,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = existingOperation.CreatedAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries
        };

        await operationRepository.UpdateAsync(operationToUpdate, valuationUpdates, cancellationToken);

        logger.LogInformation("Updated external-flow operation {OperationId} for user {UserId}.", operationId, userId);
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
}
