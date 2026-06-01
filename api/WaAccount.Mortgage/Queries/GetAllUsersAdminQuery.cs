using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetAllUsersAdminQuery(string? Filter, int Skip, int Take) : IRequest<PagedResult<AdminUserListItem>>;

public class GetAllUsersAdminQueryHandler(IUserRepository userRepository) : IRequestHandler<GetAllUsersAdminQuery, PagedResult<AdminUserListItem>>
{
    public async Task<PagedResult<AdminUserListItem>> Handle(GetAllUsersAdminQuery query, CancellationToken cancellationToken)
    {
        var (users, totalCount) = await userRepository.GetAllAsync(query.Filter, query.Skip, query.Take, cancellationToken);

        var items = users.Select(r => new AdminUserListItem
        {
            UserId = r.User.Id,
            DisplayName = r.User.DisplayName,
            IdentityProvider = r.User.IdentityProvider,
            MortgageCount = r.MortgageCount
        }).ToList();

        return new PagedResult<AdminUserListItem>
        {
            Items = items,
            TotalCount = totalCount,
            HasMore = query.Skip + items.Count < totalCount
        };
    }
}
