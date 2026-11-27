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
        var operationDate = NormalizeHelper.NormalizeDate(request.Date);
        var operationNotes = NormalizeHelper.NormalizeNotes(request.Notes);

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

        // Build operation entries
        var entries = (
            InternalEntries: new List<InternalOperationEntry>
            {
                new()
                {
                    AccountId = request.SourceAccountId,
                    Amount = -request.Amount,
                },
                new()
                {
                    AccountId = request.DestinationAccountId,
                    Amount = request.DestinationAmount ?? request.Amount,
                }
            },
            ExternalEntries: new List<ExternalOperationEntry>()
        );

        // Load existing operations
        var existingOperations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);

        var nextOperationId = GetNextOperationId(existingOperations);
        var createdAt = DateTime.UtcNow;

        // Simulate operation to validate ledger
        var simulatedOperation = new Operation
        {
            Id = nextOperationId,
            UserId = userId,
            Type = DbOperationType.Transfer,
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
            Type = DbOperationType.Transfer,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = createdAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries
        };

        var savedOperation = await operationRepository.AddAsync(operationToSave, valuationUpdates, cancellationToken);

        logger.LogInformation("Created transfer operation {OperationId} for user {UserId}.", savedOperation.Id, userId);

        return savedOperation.Id;
    }

    private static int GetNextOperationId(IReadOnlyCollection<Operation> operations) =>
        operations.Count == 0 ? 1 : operations.Max(item => item.Id) + 1;
}
