using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Services;
using WaAccount.Investments.Services.Obsolete;

namespace WaAccount.Investments.Commands;

public record DeleteOperationCommand(int OperationId, string UserId) : IRequest;

public class DeleteOperationCommandHandler(IOperationRepository operationRepository, IAccountRepository accountRepository, IInvestmentsLedgerService ledgerService, ILogger<DeleteOperationCommandHandler> logger) : IRequestHandler<DeleteOperationCommand>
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
        var ledgerValidator = new LedgerValidator(ledgerService);
        var ledgerSnapshot = ledgerValidator.CreateSnapshot(existingOperations, accounts);

        // Removing the operation; other market valuations keep their values.
        var valuationUpdates = ledgerValidator.Validate(ledgerSnapshot, simulatedOperation: null, excludedOperationId: command.OperationId);

        await operationRepository.DeleteAsync(operation, valuationUpdates, cancellationToken);
        logger.LogInformation("Deleted investment operation {OperationId} for user {UserId}.", command.OperationId, command.UserId);
    }
}
