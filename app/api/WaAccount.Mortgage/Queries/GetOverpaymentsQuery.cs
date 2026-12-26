using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Mappers;

namespace WaAccount.Mortgage.Queries;

public record GetOverpaymentsQuery(int MortgageId, string UserId) : IRequest<List<Overpayment>?>;

public class GetOverpaymentsQueryHandler(IMortgageRepository mortgageRepository) : IRequestHandler<GetOverpaymentsQuery, List<Overpayment>?>
{
    public async Task<List<Overpayment>?> Handle(GetOverpaymentsQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        return mortgage.Overpayments
            .OrderBy(o => o.PaymentDate)
            .Select(o => o.ToDto())
            .ToList();
    }
}
