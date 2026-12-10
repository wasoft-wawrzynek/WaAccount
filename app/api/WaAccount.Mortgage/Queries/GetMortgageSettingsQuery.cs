using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetMortgageSettingsQuery(int MortgageId, string UserId) : IRequest<MortgageSettingsResponse>;

public class GetMortgageSettingsQueryHandler(IMortgageRepository mortgageRepository) : IRequestHandler<GetMortgageSettingsQuery, MortgageSettingsResponse>
{
    public async Task<MortgageSettingsResponse> Handle(GetMortgageSettingsQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {query.MortgageId} not found.");

        return new MortgageSettingsResponse
        {
            TargetMonthlyPayment = mortgage.TargetMonthlyPayment
        };
    }
}
