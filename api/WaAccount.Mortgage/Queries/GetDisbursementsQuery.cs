using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Mappers;

namespace WaAccount.Mortgage.Queries;

public record GetDisbursementsQuery(int MortgageId, string UserId) : IRequest<List<Disbursement>?>;

public class GetDisbursementsQueryHandler(IMortgageRepository mortgageRepository) : IRequestHandler<GetDisbursementsQuery, List<Disbursement>?>
{
    public async Task<List<Disbursement>?> Handle(GetDisbursementsQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        return mortgage.Disbursements
            .OrderBy(t => t.Id)
            .Select(t => t.ToDto())
            .ToList();
    }
}
