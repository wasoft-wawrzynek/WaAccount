using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Domain;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Extensions;
using DbModels = WaAccount.Mortgage.Database.Models;
using DomainModels = WaAccount.Mortgage.Domain.Models;

namespace WaAccount.Mortgage.Queries;

public record GetComparisonTimelineQuery(int MortgageId, string UserId, int ScenarioId) : IRequest<ComparisonTimeline?>;

public class GetComparisonTimelineQueryHandler(
    IMortgageRepository mortgageRepository,
    IScheduleRepository scheduleRepository,
    IScenarioRepository scenarioRepository) : IRequestHandler<GetComparisonTimelineQuery, ComparisonTimeline?>
{
    private readonly ScheduleGenerator scheduleGenerator = new();

    public async Task<ComparisonTimeline?> Handle(GetComparisonTimelineQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var scenario = await scenarioRepository.GetByIdAsync(query.ScenarioId, query.MortgageId, cancellationToken);
        if (scenario is null)
        {
            return null;
        }

        var latestVersion = await scheduleRepository.GetLatestVersionAsync(query.MortgageId, cancellationToken);
        var mainEntries = latestVersion?.Entries.OrderBy(e => e.InstallmentNumber).ToList() ?? [];

        var scenarioTrancheIds = scenario.Disbursements.Select(d => d.TrancheId).ToHashSet();
        var scenarioOverpaymentIds = scenario.Overpayments.Select(o => o.OverpaymentId).ToHashSet();

        var scenarioDisbursements = mortgage.Tranches
            .Where(t => scenarioTrancheIds.Contains(t.Id) && t.DisbursementDate.HasValue)
            .Select(t => new DomainModels.Disbursement(DateTime.SpecifyKind(t.DisbursementDate!.Value, DateTimeKind.Utc).Normalize(), t.Amount))
            .OrderBy(d => d.Date)
            .ToList();

        var scenarioOverpayments = mortgage.Overpayments
            .Where(o => scenarioOverpaymentIds.Contains(o.Id))
            .Select(o => new DomainModels.Overpayment(DateTime.SpecifyKind(o.PaymentDate, DateTimeKind.Utc).Normalize(), o.Amount))
            .OrderBy(o => o.Date)
            .ToList();

        var rateChanges = mortgage.InterestRateChanges
            .OrderBy(r => r.EffectiveDate)
            .Select(r => new DomainModels.InterestRateChange(DateTime.SpecifyKind(r.EffectiveDate, DateTimeKind.Utc).Normalize(), r.NewWiborRate + mortgage.BankMargin))
            .ToList();

        List<DbModels.ScheduleEntry> scenarioEntries;
        if (scenarioDisbursements.Count > 0 && rateChanges.Count > 0)
        {
            var scenarioContext = new ScheduleContext
            {
                TotalInstallments = mortgage.TotalInstallments,
                GracePeriodMonths = mortgage.GracePeriodMonths,
                InstallmentDay = mortgage.InstallmentDay,
                Disbursements = scenarioDisbursements,
                InterestRateChanges = rateChanges,
                Overpayments = scenarioOverpayments
            };

            var generationResult = scheduleGenerator.Generate(scenarioContext);
            scenarioEntries = generationResult.Entries
                .OrderBy(e => e.InstallmentNumber)
                .Select(e => new DbModels.ScheduleEntry
                {
                    InstallmentNumber = e.InstallmentNumber,
                    PaymentDate = e.PaymentDate,
                    BalanceBefore = e.BalanceBefore,
                    InstallmentAmount = e.Payment.InstallmentAmount,
                    InterestAmount = e.Payment.InterestAmount,
                    PrincipalAmount = e.Payment.PrincipalAmount,
                    WiborRate = e.AnnualInterestRate - mortgage.BankMargin,
                    BankMargin = mortgage.BankMargin,
                    IsGracePeriod = e.IsGracePeriod
                })
                .ToList();
        }
        else
        {
            scenarioEntries = [];
        }

        var events = BuildComparisonEvents(
            mortgage,
            mainEntries,
            scenarioEntries,
            scenarioTrancheIds,
            scenarioOverpaymentIds);

        return new ComparisonTimeline
        {
            MortgageId = mortgage.Id,
            MortgageName = mortgage.Name,
            ScenarioId = scenario.Id,
            ScenarioName = scenario.Name,
            Events = events
        };
    }

    private List<ComparisonTimelineEvent> BuildComparisonEvents(
        DbModels.Mortgage mortgage,
        List<DbModels.ScheduleEntry> mainEntries,
        List<DbModels.ScheduleEntry> scenarioEntries,
        HashSet<int> scenarioTrancheIds,
        HashSet<int> scenarioOverpaymentIds)
    {
        var mainByNumber = mainEntries.ToDictionary(e => e.InstallmentNumber);
        var scenarioByNumber = scenarioEntries.ToDictionary(e => e.InstallmentNumber);

        var maxInstallment = Math.Max(
            mainByNumber.Keys.Count > 0 ? mainByNumber.Keys.Max() : 0,
            scenarioByNumber.Keys.Count > 0 ? scenarioByNumber.Keys.Max() : 0);

        var mainOverpayments = mortgage.Overpayments
            .OrderBy(o => o.PaymentDate)
            .ToList();

        var scenarioOverpayments = mortgage.Overpayments
            .Where(o => scenarioOverpaymentIds.Contains(o.Id))
            .OrderBy(o => o.PaymentDate)
            .ToList();

        var allDisbursements = mortgage.Tranches
            .Where(t => t.DisbursementDate.HasValue)
            .OrderBy(t => t.DisbursementDate)
            .ToList();

        var events = new List<ComparisonTimelineEvent>();

        decimal mainCumulativePaid = 0m;
        decimal scenarioCumulativePaid = 0m;

        int mainOpIdx = 0;
        int scenarioOpIdx = 0;
        int disbursementIdx = 0;

        for (var installmentNumber = 1; installmentNumber <= maxInstallment; installmentNumber++)
        {
            var mainEntry = mainByNumber.GetValueOrDefault(installmentNumber);
            var scenarioEntry = scenarioByNumber.GetValueOrDefault(installmentNumber);

            var date = DateTime.SpecifyKind(
                (mainEntry?.PaymentDate ?? scenarioEntry?.PaymentDate) ?? DateTime.UtcNow,
                DateTimeKind.Utc);

            // Add disbursement events that occurred before this installment
            while (disbursementIdx < allDisbursements.Count &&
                   DateTime.SpecifyKind(allDisbursements[disbursementIdx].DisbursementDate!.Value, DateTimeKind.Utc) <= date)
            {
                var tranche = allDisbursements[disbursementIdx];
                events.Add(new ComparisonDisbursementEvent
                {
                    Date = tranche.DisbursementDate!.Value,
                    Amount = tranche.Amount,
                    IsInMain = true,
                    IsInScenario = scenarioTrancheIds.Contains(tranche.Id)
                });
                disbursementIdx++;
            }

            // Add main overpayments before this installment
            while (mainOpIdx < mainOverpayments.Count &&
                   DateTime.SpecifyKind(mainOverpayments[mainOpIdx].PaymentDate, DateTimeKind.Utc) <= date)
            {
                var op = mainOverpayments[mainOpIdx];
                var isInScenario = scenarioOverpaymentIds.Contains(op.Id);

                if (!isInScenario)
                {
                    events.Add(new ComparisonOverpaymentEvent
                    {
                        Date = op.PaymentDate,
                        Amount = op.Amount,
                        IsInMain = true,
                        IsInScenario = false
                    });
                }

                mainCumulativePaid += op.Amount;
                mainOpIdx++;
            }

            // Add scenario overpayments before this installment (only those not already added from main)
            while (scenarioOpIdx < scenarioOverpayments.Count &&
                   DateTime.SpecifyKind(scenarioOverpayments[scenarioOpIdx].PaymentDate, DateTimeKind.Utc) <= date)
            {
                var op = scenarioOverpayments[scenarioOpIdx];
                events.Add(new ComparisonOverpaymentEvent
                {
                    Date = op.PaymentDate,
                    Amount = op.Amount,
                    IsInMain = true,
                    IsInScenario = true
                });
                scenarioCumulativePaid += op.Amount;
                scenarioOpIdx++;
            }

            if (mainEntry != null)
            {
                mainCumulativePaid += mainEntry.InstallmentAmount;
            }

            if (scenarioEntry != null)
            {
                scenarioCumulativePaid += scenarioEntry.InstallmentAmount;
            }

            var mainRemainingPrincipal = mainEntry != null
                ? Math.Max(0m, mainEntry.BalanceBefore - mainEntry.PrincipalAmount)
                : 0m;

            var scenarioRemainingPrincipal = scenarioEntry != null
                ? Math.Max(0m, scenarioEntry.BalanceBefore - scenarioEntry.PrincipalAmount)
                : 0m;

            var mainTotalCost = mainCumulativePaid + mainRemainingPrincipal;
            var scenarioTotalCost = scenarioCumulativePaid + scenarioRemainingPrincipal;

            events.Add(new ComparisonInstallmentEvent
            {
                Date = date,
                InstallmentNumber = installmentNumber,
                MainInstallmentAmount = mainEntry?.InstallmentAmount ?? 0m,
                MainTotalPaid = mainCumulativePaid,
                MainRemainingPrincipal = mainRemainingPrincipal,
                MainTotalCost = mainTotalCost,
                ScenarioInstallmentAmount = scenarioEntry?.InstallmentAmount ?? 0m,
                ScenarioTotalPaid = scenarioCumulativePaid,
                ScenarioRemainingPrincipal = scenarioRemainingPrincipal,
                ScenarioTotalCost = scenarioTotalCost,
                CostDifference = scenarioTotalCost - mainTotalCost
            });
        }

        events.Sort((a, b) => a.Date.CompareTo(b.Date));

        return events;
    }
}
