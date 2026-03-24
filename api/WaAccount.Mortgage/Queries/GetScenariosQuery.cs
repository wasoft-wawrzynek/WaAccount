using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetScenariosQuery(int MortgageId, string UserId) : IRequest<List<MortgageScenarioDto>?>;

public class GetScenariosQueryHandler(
    IMortgageRepository mortgageRepository,
    IScenarioRepository scenarioRepository) : IRequestHandler<GetScenariosQuery, List<MortgageScenarioDto>?>
{
    public async Task<List<MortgageScenarioDto>?> Handle(GetScenariosQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var scenarios = await scenarioRepository.GetByMortgageIdAsync(query.MortgageId, cancellationToken);

        return scenarios.Select(s => new MortgageScenarioDto
        {
            Id = s.Id,
            Name = s.Name,
            TrancheIds = s.Disbursements.Select(d => d.TrancheId).ToList(),
            OverpaymentIds = s.Overpayments.Select(o => o.OverpaymentId).ToList()
        }).ToList();
    }
}
