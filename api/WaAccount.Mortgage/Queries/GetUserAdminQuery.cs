using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetUserAdminQuery(string UserId) : IRequest<AdminUserListItem?>;

public class GetUserAdminQueryHandler(IUserRepository userRepository) : IRequestHandler<GetUserAdminQuery, AdminUserListItem?>
{
    public async Task<AdminUserListItem?> Handle(GetUserAdminQuery query, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(query.UserId, cancellationToken);
        if (user is null)
            return null;

        return new AdminUserListItem
        {
            UserId = user.Id,
            DisplayName = user.DisplayName,
            IdentityProvider = user.IdentityProvider,
            MortgageCount = user.Mortgages.Count
        };
    }
}
