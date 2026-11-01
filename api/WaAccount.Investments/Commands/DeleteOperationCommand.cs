using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record DeleteOperationCommand(int OperationId, string UserId) : IRequest;

public class DeleteOperationCommandHandler(IInvestmentOperationRepository operationRepository, IInvestmentAccountRepository accountRepository, IInvestmentsLedgerService ledgerService, ILogger<DeleteOperationCommandHandler> logger) : IRequestHandler<DeleteOperationCommand>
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
        var simulatedOperations = existingOperations.Where(item => item.Id != command.OperationId).ToList();
        var accounts = await accountRepository.GetByUserIdAsync(command.UserId, includeArchived: true, cancellationToken);
        var accountKindsById = accounts.ToDictionary(item => item.Id, item => item.Kind);
        var accountCurrenciesById = accounts.ToDictionary(item => item.Id, item => item.CurrencyCode);
        ledgerService.BuildState(simulatedOperations, accountKindsById, accountCurrenciesById);

        await operationRepository.DeleteAsync(operation, cancellationToken);
        logger.LogInformation("Deleted investment operation {OperationId} for user {UserId}.", command.OperationId, command.UserId);
    }
}
