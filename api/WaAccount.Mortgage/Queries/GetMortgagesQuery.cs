using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetMortgagesQuery(string UserId) : IRequest<List<MortgageListItem>>;

public class GetMortgagesQueryHandler(IMortgageRepository mortgageRepository) : IRequestHandler<GetMortgagesQuery, List<MortgageListItem>>
{
    public async Task<List<MortgageListItem>> Handle(GetMortgagesQuery query, CancellationToken cancellationToken)
    {
        var mortgages = await mortgageRepository.GetByUserIdAsync(query.UserId, cancellationToken);

        return mortgages.Select(m => new MortgageListItem
        {
            Id = m.Id,
            Name = m.Name,
            TotalInstallments = m.TotalInstallments,
            TotalLoanAmount = m.Disbursements.Sum(t => t.Amount),
            CreatedAt = m.CreatedAt
        }).ToList();
    }
}
