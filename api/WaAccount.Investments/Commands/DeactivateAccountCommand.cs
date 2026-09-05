using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Commands;

public record DeactivateAccountCommand(string UserId, int AccountId) : IRequest;

public class DeactivateAccountCommandHandler(IRetirementAccountRepository repository, ILogger<DeactivateAccountCommandHandler> logger) : IRequestHandler<DeactivateAccountCommand>
{
    public async Task Handle(DeactivateAccountCommand command, CancellationToken cancellationToken)
    {
        var account = await repository.GetByIdAsync(command.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.AccountId} not found.");

        var deactivated = account with { IsActive = false };
        await repository.UpdateAsync(deactivated, cancellationToken);

        logger.LogInformation("Deactivated account {AccountId} for user {UserId}", command.AccountId, command.UserId);
    }
}
