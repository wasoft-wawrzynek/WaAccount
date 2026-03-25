using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetScenariosQuery(int MortgageId, string UserId) : IRequest<List<ScenarioSummary>?>;

public class GetScenariosQueryHandler(
    IMortgageRepository mortgageRepository,
    IScenarioRepository scenarioRepository) : IRequestHandler<GetScenariosQuery, List<ScenarioSummary>?>
{
    public async Task<List<ScenarioSummary>?> Handle(GetScenariosQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var scenarios = await scenarioRepository.GetAlternativeScenariosAsync(query.MortgageId, cancellationToken);

        return scenarios.Select(s => new ScenarioSummary
        {
            Id = s.Id,
            Name = s.Name,
            DisbursementIds = s.Disbursements.Select(d => d.Id).ToList(),
            OverpaymentIds = s.Overpayments.Select(o => o.Id).ToList()
        }).ToList();
    }
}
