using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record GrantAccountAccessCommand(string OwnerUserId, int AccountId, GrantAccountAccessRequest Request) : IRequest<int>;

public class GrantAccountAccessCommandHandler(
    IRetirementAccountRepository accountRepository,
    AccountAccessRepository accessRepository) : IRequestHandler<GrantAccountAccessCommand, int>
{
    public async Task<int> Handle(GrantAccountAccessCommand command, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(command.AccountId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.AccountId} not found.");

        if (account.UserId != command.OwnerUserId)
            throw new UnauthorizedAccessException("Only the account owner can grant access.");

        var existing = await accessRepository.FindAsync(command.AccountId, command.Request.SharedWithUserId, cancellationToken);
        if (existing != null)
            return existing.Id;

        var access = new WaAccount.Investments.Database.Models.AccountAccess
        {
            AccountId = command.AccountId,
            OwnerUserId = command.OwnerUserId,
            SharedWithUserId = command.Request.SharedWithUserId,
            CreatedAt = DateTime.UtcNow,
        };

        return await accessRepository.AddAsync(access, cancellationToken);
    }
}

public record RevokeAccountAccessCommand(string OwnerUserId, int AccountId, int AccessId) : IRequest;

public class RevokeAccountAccessCommandHandler(IRetirementAccountRepository accountRepository, AccountAccessRepository accessRepository) : IRequestHandler<RevokeAccountAccessCommand>
{
    public async Task Handle(RevokeAccountAccessCommand command, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(command.AccountId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.AccountId} not found.");

        if (account.UserId != command.OwnerUserId)
            throw new UnauthorizedAccessException("Only the account owner can revoke access.");

        await accessRepository.RemoveAsync(command.AccessId, cancellationToken);
    }
}
