using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetAccountAccessQuery(string OwnerUserId, int AccountId) : IRequest<List<AccountAccessDto>>;

public class GetAccountAccessQueryHandler(
    IRetirementAccountRepository accountRepository,
    AccountAccessRepository accessRepository) : IRequestHandler<GetAccountAccessQuery, List<AccountAccessDto>>
{
    public async Task<List<AccountAccessDto>> Handle(GetAccountAccessQuery query, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(query.AccountId, cancellationToken);
        if (account == null || account.UserId != query.OwnerUserId)
            return [];

        var accesses = await accessRepository.GetByAccountAsync(query.AccountId, cancellationToken);
        return accesses.Select(a => new AccountAccessDto(a.Id, a.SharedWithUserId)).ToList();
    }
}
