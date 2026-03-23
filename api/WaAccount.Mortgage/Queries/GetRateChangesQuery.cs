using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Mappers;

namespace WaAccount.Mortgage.Queries;

public record GetRateChangesQuery(int MortgageId, string UserId) : IRequest<RateChangesResult?>;

public class GetRateChangesQueryHandler(IMortgageRepository mortgageRepository) : IRequestHandler<GetRateChangesQuery, RateChangesResult?>
{
    public async Task<RateChangesResult?> Handle(GetRateChangesQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        return new RateChangesResult
        {
            BankMargin = mortgage.BankMargin,
            RateChanges = mortgage.InterestRateChanges
                .OrderBy(c => c.EffectiveDate)
                .Select(c => c.ToDto())
                .ToList()
        };
    }
}
