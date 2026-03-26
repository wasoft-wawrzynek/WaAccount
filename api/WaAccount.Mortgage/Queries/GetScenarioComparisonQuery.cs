using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetScenarioComparisonQuery(int MortgageId, int ScenarioId, string UserId) : IRequest<ScenarioComparison?>;

public class GetScenarioComparisonQueryHandler(
    IMortgageRepository mortgageRepository,
    IScenarioRepository scenarioRepository) : IRequestHandler<GetScenarioComparisonQuery, ScenarioComparison?>
{
    public async Task<ScenarioComparison?> Handle(GetScenarioComparisonQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var mainScenario = await scenarioRepository.GetMainScenarioAsync(query.MortgageId, cancellationToken);
        var altScenario = await scenarioRepository.GetWithDetailsAsync(query.ScenarioId, query.MortgageId, cancellationToken);

        if (altScenario is null)
        {
            return null;
        }

        var mainEntries = mainScenario?.Entries
            .OrderBy(e => e.InstallmentNumber)
            .ToList() ?? [];

        var altEntries = altScenario.Entries
            .OrderBy(e => e.InstallmentNumber)
            .ToList();

        var mainOverpayments = mortgage.Overpayments.OrderBy(o => o.PaymentDate).ToList();
        var altOverpayments = altScenario.Overpayments.OrderBy(o => o.PaymentDate).ToList();

        var altDisbursementIds = altScenario.Disbursements.Select(d => d.Id).ToHashSet();
        var altOverpaymentIds = altScenario.Overpayments.Select(o => o.Id).ToHashSet();

        var rows = BuildComparisonRows(mainEntries, altEntries, mainOverpayments, altOverpayments);
        var events = BuildEvents(mortgage, altDisbursementIds, altOverpaymentIds);

        return new ScenarioComparison
        {
            MortgageName = mortgage.Name,
            AltScenarioName = altScenario.Name,
            Rows = rows,
            Events = events
        };
    }

    private static List<ComparisonRow> BuildComparisonRows(
        List<Database.Models.Installment> mainEntries,
        List<Database.Models.Installment> altEntries,
        List<Database.Models.Overpayment> mainOverpayments,
        List<Database.Models.Overpayment> altOverpayments)
    {
        var maxInstallments = Math.Max(mainEntries.Count, altEntries.Count);
        var rows = new List<ComparisonRow>(maxInstallments);

        decimal mainCumulativePaid = 0;
        decimal altCumulativePaid = 0;
        var mainOvpIdx = 0;
        var altOvpIdx = 0;

        for (var i = 0; i < maxInstallments; i++)
        {
            var mainEntry = i < mainEntries.Count ? mainEntries[i] : null;
            var altEntry = i < altEntries.Count ? altEntries[i] : null;
            var date = mainEntry?.PaymentDate ?? altEntry!.PaymentDate;

            while (mainOvpIdx < mainOverpayments.Count && mainOverpayments[mainOvpIdx].PaymentDate <= date)
            {
                mainCumulativePaid += mainOverpayments[mainOvpIdx].Amount;
                mainOvpIdx++;
            }

            while (altOvpIdx < altOverpayments.Count && altOverpayments[altOvpIdx].PaymentDate <= date)
            {
                altCumulativePaid += altOverpayments[altOvpIdx].Amount;
                altOvpIdx++;
            }

            if (mainEntry is not null)
            {
                mainCumulativePaid += mainEntry.InstallmentAmount;
            }

            if (altEntry is not null)
            {
                altCumulativePaid += altEntry.InstallmentAmount;
            }

            var mainRemaining = mainEntry is not null
                ? mainEntry.BalanceBefore - mainEntry.PrincipalAmount
                : 0m;

            var altRemaining = altEntry is not null
                ? altEntry.BalanceBefore - altEntry.PrincipalAmount
                : 0m;

            rows.Add(new ComparisonRow
            {
                InstallmentNumber = i + 1,
                Date = date,
                MainInstallmentAmount = mainEntry?.InstallmentAmount,
                MainTotalPaid = mainCumulativePaid,
                MainRemainingPrincipal = mainRemaining,
                MainTotalCost = mainCumulativePaid + mainRemaining,
                AltInstallmentAmount = altEntry?.InstallmentAmount,
                AltTotalPaid = altCumulativePaid,
                AltRemainingPrincipal = altRemaining,
                AltTotalCost = altCumulativePaid + altRemaining,
                CostDifference = (altCumulativePaid + altRemaining) - (mainCumulativePaid + mainRemaining)
            });
        }

        return rows;
    }

    private static List<ComparisonEvent> BuildEvents(
        Database.Models.Mortgage mortgage,
        HashSet<int> altDisbursementIds,
        HashSet<int> altOverpaymentIds)
    {
        var events = new List<ComparisonEvent>();

        foreach (var disbursement in mortgage.Disbursements.Where(d => d.DisbursementDate.HasValue).OrderBy(d => d.DisbursementDate))
        {
            var inAlt = altDisbursementIds.Contains(disbursement.Id);
            events.Add(new ComparisonEvent
            {
                Type = "disbursement",
                Date = disbursement.DisbursementDate!.Value,
                Amount = disbursement.Amount,
                Scope = inAlt ? "both" : "mainOnly"
            });
        }

        foreach (var overpayment in mortgage.Overpayments.OrderBy(o => o.PaymentDate))
        {
            var inAlt = altOverpaymentIds.Contains(overpayment.Id);
            events.Add(new ComparisonEvent
            {
                Type = "overpayment",
                Date = overpayment.PaymentDate,
                Amount = overpayment.Amount,
                Scope = inAlt ? "both" : "mainOnly"
            });
        }

        events.Sort((a, b) => a.Date.CompareTo(b.Date));
        return events;
    }
}
