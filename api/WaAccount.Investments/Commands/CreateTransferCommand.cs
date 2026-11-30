using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Extensions;
using WaAccount.Investments.Services;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Commands;

public record CreateTransferCommand(string UserId, TransferOperationRequest Request) : IRequest<int>;

public class CreateTransferCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    ILogger<CreateTransferCommandHandler> logger)
    : IRequestHandler<CreateTransferCommand, int>
{
    public async Task<int> Handle(CreateTransferCommand command, CancellationToken cancellationToken)
    {
        var (userId, request) = command;

        // Normalize input
        var operationDate = request.Date.AsUtc();
        var operationNotes = request.Notes.TrimToNull();

        // Load accounts (the full list is also needed for ledger validation)
        var allAccounts = await accountRepository.GetByUserIdAsync(userId, includeInactive: true, cancellationToken);

        var sourceAccount = allAccounts.Find(item => item.Id == request.SourceAccountId)
            ?? throw new InvalidOperationException($"Source account {request.SourceAccountId} not found.");
        var destinationAccount = allAccounts.Find(item => item.Id == request.DestinationAccountId)
            ?? throw new InvalidOperationException($"Destination account {request.DestinationAccountId} not found.");

        // Validate accounts are active
        if (!sourceAccount.IsActive)
        {
            throw new InvalidOperationException($"Cannot use archived source account {sourceAccount.Id}.");
        }

        if (!destinationAccount.IsActive)
        {
            throw new InvalidOperationException($"Cannot use archived destination account {destinationAccount.Id}.");
        }

        // Validate destination amount against account currencies
        var sameCurrency = sourceAccount.HasSameCurrencyAs(destinationAccount);
        if (sameCurrency && request.DestinationAmount.HasValue)
        {
            throw new InvalidOperationException("DestinationAmount must be empty when transfer currencies are identical.");
        }

        if (!sameCurrency && !request.DestinationAmount.HasValue)
        {
            throw new InvalidOperationException("DestinationAmount is required when transfer currencies differ.");
        }

        // Load existing operations
        var existingOperations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);

        // Build the operation; its temporary id orders it after existing same-date operations in the ledger check below
        var operation = new Operation
        {
            Id = existingOperations.Select(item => item.Id).DefaultIfEmpty().Max() + 1,
            UserId = userId,
            Type = DbOperationType.Transfer,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = request.SourceAccountId,
                    Amount = -request.Amount,
                },
                new InternalOperationEntry
                {
                    AccountId = request.DestinationAccountId,
                    Amount = request.DestinationAmount ?? request.Amount,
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

        logger.LogInformation("Created transfer operation {OperationId} for user {UserId}.", savedOperation.Id, userId);

        return savedOperation.Id;
    }
}
