using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Extensions;
using WaAccount.Investments.Services;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Commands;

public record UpdateMarketValuationAdjustmentCommand(int OperationId, string UserId, MarketValuationAdjustmentOperationRequest Request) : IRequest;

public class UpdateMarketValuationAdjustmentCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    ILogger<UpdateMarketValuationAdjustmentCommandHandler> logger)
    : IRequestHandler<UpdateMarketValuationAdjustmentCommand>
{
    public async Task Handle(UpdateMarketValuationAdjustmentCommand command, CancellationToken cancellationToken)
    {
        var (operationId, userId, request) = command;

        // Get existing operation
        var existingOperation = await operationRepository.GetByIdAsync(operationId, userId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {operationId} not found.");

        // An update must never convert an operation into another type (e.g. a year-end interest accrual into a transfer)
        if (existingOperation.Type != DbOperationType.MarketValuationAdjustment)
        {
            throw new InvalidOperationException(
                $"Operation {existingOperation.Id} is of type {existingOperation.Type} and cannot be updated as {DbOperationType.MarketValuationAdjustment}.");
        }

        // Normalize input
        var operationDate = request.Date.AsUtc();
        var operationNotes = request.Notes.TrimToNull();

        // Load accounts (the full list is also needed for ledger validation)
        var allAccounts = await accountRepository.GetByUserIdAsync(userId, includeInactive: true, cancellationToken);

        var destinationAccount = allAccounts.Find(item => item.Id == request.DestinationAccountId)
            ?? throw new InvalidOperationException($"Destination account {request.DestinationAccountId} not found.");

        // Validate account is active
        if (!destinationAccount.IsActive)
        {
            throw new InvalidOperationException($"Cannot use archived destination account {destinationAccount.Id}.");
        }

        // Validate account kind
        if (!destinationAccount.IsMarketValued())
        {
            throw new InvalidOperationException("Destination account for market valuation adjustment must be a market-valued account.");
        }

        // Load existing operations
        var existingOperations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);

        // Calculate delta between requested value and current balance before this operation (excluding this operation)
        var currentBalance = existingOperations
            .Where(item => item.Id != operationId &&
                (item.Date < operationDate || (item.Date == operationDate && item.Id < operationId)))
            .SelectMany(item => item.InternalOperationEntries)
            .Where(entry => entry.AccountId == request.DestinationAccountId)
            .Sum(entry => entry.Amount);

        // A 0 delta is valid here: the valuation still pins the account value if earlier operations change later
        // (and rebalancing can legitimately bring an existing valuation to 0, e.g. before editing only its notes).
        var delta = request.CurrentAccountValue - currentBalance;

        // Build operation entries with calculated delta
        var entries = (
            InternalEntries: new List<InternalOperationEntry>
            {
                new()
                {
                    AccountId = request.DestinationAccountId,
                    Amount = delta,
                }
            },
            ExternalEntries: new List<ExternalOperationEntry>()
        );

        // Simulate updated operation to validate ledger
        var simulatedOperation = new Operation
        {
            Id = operationId,
            UserId = userId,
            Type = DbOperationType.MarketValuationAdjustment,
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
            Type = DbOperationType.MarketValuationAdjustment,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = existingOperation.CreatedAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries
        };

        await operationRepository.UpdateAsync(operationToUpdate, valuationUpdates, cancellationToken);

        logger.LogInformation("Updated market-valuation-adjustment operation {OperationId} for user {UserId}.", operationId, userId);
    }
}
