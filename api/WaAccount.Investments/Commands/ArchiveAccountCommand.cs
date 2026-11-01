using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Commands;

public record ArchiveAccountCommand(int AccountId, string UserId) : IRequest;

public class ArchiveAccountCommandHandler(IInvestmentAccountRepository accountRepository, ILogger<ArchiveAccountCommandHandler> logger) : IRequestHandler<ArchiveAccountCommand>
{
    public async Task Handle(ArchiveAccountCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var account = await accountRepository.GetByIdAsync(command.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.AccountId} not found.");

        if (!account.IsArchived)
        {
            account.IsArchived = true;
            account.UpdatedAt = DateTime.UtcNow;
            await accountRepository.UpdateAsync(account, cancellationToken);
        }

        logger.LogInformation("Archived investment account {AccountId} for user {UserId}.", command.AccountId, command.UserId);
    }
}
