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

        // An update must never convert an operation into another type (e.g. a year-end interest accrual into a transfer)
        if (existingOperation.Type != DbOperationType.ExternalFlow)
        {
            throw new InvalidOperationException(
                $"Operation {existingOperation.Id} is of type {existingOperation.Type} and cannot be updated as {DbOperationType.ExternalFlow}.");
        }

        // Normalize input
        var operationDate = request.Date.AsUtc();
        var operationNotes = request.Notes.TrimToNull();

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
                        CurrencyCode = CurrencyHelper.MainCurrencyCode,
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
                    CurrencyCode = CurrencyHelper.MainCurrencyCode,
                }
            }
        );
    }
}
