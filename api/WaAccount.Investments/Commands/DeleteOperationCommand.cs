using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record DeleteOperationCommand(int OperationId, string UserId) : IRequest;

public class DeleteOperationCommandHandler(IOperationRepository operationRepository, IAccountRepository accountRepository, ILogger<DeleteOperationCommandHandler> logger) : IRequestHandler<DeleteOperationCommand>
{
    public async Task Handle(DeleteOperationCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var operation = await operationRepository.GetByIdAsync(command.OperationId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {command.OperationId} not found.");

        var existingOperations = await operationRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        var accounts = await accountRepository.GetByUserIdAsync(command.UserId, includeInactive: true, cancellationToken);

        // Validate the ledger after the removal: other market valuations are rebalanced to keep their values,
        // then the replay throws if any ledger rule is broken
        var operationsAfter = existingOperations
            .Where(item => item.Id != command.OperationId)
            .ToList();
        var valuationUpdates = MarketValuationRebalancer.Rebalance(existingOperations, operationsAfter, writtenOperationId: command.OperationId);
        LedgerState.Build(MarketValuationRebalancer.Apply(operationsAfter, valuationUpdates), accounts);

        await operationRepository.DeleteAsync(operation, valuationUpdates, cancellationToken);
        logger.LogInformation("Deleted investment operation {OperationId} for user {UserId}.", command.OperationId, command.UserId);
    }
}
