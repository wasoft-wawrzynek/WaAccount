using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetAccountAccessQuery(string OwnerUserId, int AccountId) : IRequest<List<AccountAccess>>;

public class GetAccountAccessQueryHandler(
    IRetirementAccountRepository accountRepository,
    AccountAccessRepository accessRepository) : IRequestHandler<GetAccountAccessQuery, List<AccountAccess>>
{
    public async Task<List<AccountAccess>> Handle(GetAccountAccessQuery query, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(query.AccountId, cancellationToken);
        if (account == null || account.UserId != query.OwnerUserId)
            return new List<AccountAccess>();

        var accesses = await accessRepository.GetByAccountAsync(query.AccountId, cancellationToken);
        return accesses.Select(a => new AccountAccess(a.Id, a.SharedWithUserId)).ToList();
    }
}
