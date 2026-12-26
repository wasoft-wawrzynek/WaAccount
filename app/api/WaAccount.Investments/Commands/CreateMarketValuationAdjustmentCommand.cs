using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Extensions;
using WaAccount.Investments.Services;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Commands;

public record CreateMarketValuationAdjustmentCommand(string UserId, MarketValuationAdjustmentOperationRequest Request) : IRequest<int>;

public class CreateMarketValuationAdjustmentCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    ILogger<CreateMarketValuationAdjustmentCommandHandler> logger)
    : IRequestHandler<CreateMarketValuationAdjustmentCommand, int>
{
    public async Task<int> Handle(CreateMarketValuationAdjustmentCommand command, CancellationToken cancellationToken)
    {
        var (userId, request) = command;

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

        // Calculate delta between requested value and current balance before this operation
        var currentBalance = existingOperations
            .Where(item => item.Date <= operationDate) // the new operation gets the highest id, so it follows same-date operations
            .SelectMany(item => item.InternalOperationEntries)
            .Where(entry => entry.AccountId == request.DestinationAccountId)
            .Sum(entry => entry.Amount);

        var delta = request.CurrentAccountValue - currentBalance;
        if (delta == 0)
        {
            throw new InvalidOperationException("Current account value matches the existing balance. No market valuation update is needed.");
        }

        // Build the operation; its temporary id orders it after existing same-date operations in the ledger check below
        var operation = new Operation
        {
            Id = existingOperations.Select(item => item.Id).DefaultIfEmpty().Max() + 1,
            UserId = userId,
            Type = DbOperationType.MarketValuationAdjustment,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = request.DestinationAccountId,
                    Amount = delta,
                }
            ],
            ExternalOperationEntries = [],
        };

        // Validate the ledger after the write: other market valuations are rebalanced to keep their values,
        // then the replay throws if any ledger rule is broken
        List<Operation> operationsAfter = [.. existingOperations, operation];
        var valuationUpdates = MarketValuationRebalancer.Rebalance(existingOperations, operationsAfter, writtenOperationId: operation.Id);
        LedgerState.Build(MarketValuationRebalancer.Apply(operationsAfter, valuationUpdates), allAccounts);

        // Persist the operation; the database assigns its real id
        operation.Id = 0;
        var savedOperation = await operationRepository.AddAsync(operation, valuationUpdates, cancellationToken);

        logger.LogInformation("Created market-valuation-adjustment operation {OperationId} for user {UserId}.", savedOperation.Id, userId);

        return savedOperation.Id;
    }
}
