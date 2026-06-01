using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetUserMortgagesQuery(string UserId, string? Filter) : IRequest<List<UserMortgageItem>>;

public class GetUserMortgagesQueryHandler(IMortgageRepository mortgageRepository) : IRequestHandler<GetUserMortgagesQuery, List<UserMortgageItem>>
{
    public async Task<List<UserMortgageItem>> Handle(GetUserMortgagesQuery query, CancellationToken cancellationToken)
    {
        var mortgages = await mortgageRepository.GetAllAsync(query.Filter, cancellationToken);

        return mortgages.Select(m => new UserMortgageItem
        {
            MortgageId = m.Id,
            Name = m.Name,
            OwnerDisplayName = m.Owner.DisplayName,
            TotalLoanAmount = m.Disbursements.Sum(d => d.Amount),
            TotalInstallments = m.TotalInstallments,
            IsAssigned = m.Users.Any(u => u.Id == query.UserId),
            IsOwner = m.OwnerId == query.UserId
        }).ToList();
    }
}
