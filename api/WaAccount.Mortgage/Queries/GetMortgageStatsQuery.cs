using System;
using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Domain;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Helpers;
using MortgageModel = WaAccount.Mortgage.Database.Models.Mortgage;
using OverpaymentModel = WaAccount.Mortgage.Database.Models.Overpayment;
using ScheduleEntryModel = WaAccount.Mortgage.Database.Models.Installment;

namespace WaAccount.Mortgage.Queries;

public record GetMortgageStatsQuery(int MortgageId, string UserId) : IRequest<MortgageStats?>;

public class GetMortgageStatsQueryHandler(IMortgageRepository mortgageRepository, IScenarioRepository scenarioRepository) : IRequestHandler<GetMortgageStatsQuery, MortgageStats?>
{
    private const decimal BalanceMilestoneStep = 100_000m;

    public async Task<MortgageStats?> Handle(GetMortgageStatsQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var mainScenario = await scenarioRepository.GetMainScenarioAsync(query.MortgageId, cancellationToken);
        var sortedEntries = mainScenario?.Entries.OrderBy(e => e.InstallmentNumber).ToList() ?? [];

        var today = DateTime.UtcNow.Date;

        var installmentsAsOfToday = sortedEntries.Where(e => e.PaymentDate.Date <= today).ToList();
        var overpaymentsAsOfToday = mortgage.Overpayments.Where(o => o.PaymentDate.Date <= today).ToList();

        var principalPaid = CalculatePrincipalPaid(installmentsAsOfToday, overpaymentsAsOfToday);
        var currentBalance = CalculateCurrentBalance(mortgage, principalPaid, today);

        var progress = BuildProgress(mortgage, installmentsAsOfToday.Count, principalPaid);

        var nextInstallment = BuildNextInstallmentStats(mortgage, sortedEntries, today);

        var paymentsToDate = new PaymentsToDateStats(
            Installments: BuildCurrentInstallments(installmentsAsOfToday),
            Overpayments: BuildCurrentOverpayments(overpaymentsAsOfToday)
        );

        MortgageEstimates? estimates = null;
        if (mortgage.TargetMonthlyPayment.HasValue)
        {
            estimates = GenerateEstimates(mortgage, mortgage.TargetMonthlyPayment.Value, today, currentBalance);
        }

        return new MortgageStats(currentBalance, progress, nextInstallment, paymentsToDate, estimates);
    }

    private MortgageEstimates GenerateEstimates(MortgageModel mortgage, decimal targetMonthlyPayment, DateTime today, decimal currentBalance)
    {
        var context = ScheduleContextBuilder.FromDatabase()
            .FromMortgage(mortgage)
            .Build();

        context.Projection = new ProjectionConfig(targetMonthlyPayment, today);

        var result = new ScheduleGenerator().Generate(context);

        var futureInstallments = result.Entries
            .Where(e => e.PaymentDate.Date > today && e.Payment.InstallmentAmount > 0)
            .OrderBy(e => e.InstallmentNumber)
            .ToList();

        var futureOverpayments = result.OverpaymentBreakdowns
            .Where(o => o.PaymentDate.Date > today)
            .OrderBy(o => o.PaymentDate)
            .ToList();

        var estimatedPayoffDate = futureInstallments.Count > 0
            ? futureInstallments[^1].PaymentDate
            : (DateTime?)null;

        var milestones = BuildBalanceMilestones(currentBalance, futureInstallments, futureOverpayments);

        return new MortgageEstimates(estimatedPayoffDate, milestones);
    }

    private static List<BalanceMilestone> BuildBalanceMilestones(decimal currentBalance, IReadOnlyList<Domain.Models.Installment> futureInstallments, IReadOnlyList<Domain.Models.OverpaymentBreakdown> futureOverpayments)
    {
        var nextThreshold = Math.Floor(currentBalance / BalanceMilestoneStep) * BalanceMilestoneStep;
        if (nextThreshold <= 0)
        {
            return [];
        }

        var repaymentEvents = futureInstallments
            .Select(installment => new BalanceReductionEvent(installment.PaymentDate, 0, installment.Payment.PrincipalAmount))
            .Concat(futureOverpayments.Select(overpayment => new BalanceReductionEvent(overpayment.PaymentDate, 1, overpayment.PrincipalReduction)))
            .OrderBy(repaymentEvent => repaymentEvent.PaymentDate)
            .ThenBy(repaymentEvent => repaymentEvent.Order)
            .ToList();

        var tempBalance = currentBalance;
        var milestones = new List<BalanceMilestone>();

        foreach (var evt in repaymentEvents)
        {
            tempBalance -= evt.PrincipalAmount;
            if (tempBalance <= nextThreshold)
            {
                milestones.Add(new BalanceMilestone(nextThreshold, evt.PaymentDate));
                nextThreshold -= BalanceMilestoneStep;
                if (nextThreshold <= 0)
                {
                    break;
                }
            }
        }

        return milestones;
    }

    private record BalanceReductionEvent(DateTime PaymentDate, int Order, decimal PrincipalAmount);

    private static decimal CalculatePrincipalPaid(IEnumerable<ScheduleEntryModel> installmentsAsOfToday, IEnumerable<OverpaymentModel> overpaymentsAsOfToday)
    {
        var principalPaidFromInstallments = installmentsAsOfToday.Sum(e => e.PrincipalAmount);
        var overpaymentPrincipalPaid = overpaymentsAsOfToday.Sum(o => o.PrincipalReduction);
        return principalPaidFromInstallments + overpaymentPrincipalPaid;
    }

    private static decimal CalculateCurrentBalance(MortgageModel mortgage, decimal principalPaid, DateTime today)
    {
        var disbursedAsOfToday = mortgage.Disbursements
            .Where(t => t.DisbursementDate.HasValue && t.DisbursementDate.Value.Date <= today)
            .Sum(t => t.Amount);

        return Math.Max(0m, disbursedAsOfToday - principalPaid);
    }

    private static PaymentStats BuildCurrentInstallments(IEnumerable<ScheduleEntryModel> installmentsAsOfToday)
    {
        return new PaymentStats(
            Principal: installmentsAsOfToday.Sum(e => e.PrincipalAmount),
            Interest: installmentsAsOfToday.Sum(e => e.InterestAmount),
            Total: installmentsAsOfToday.Sum(e => e.InstallmentAmount));
    }

    private static PaymentStats BuildCurrentOverpayments(IEnumerable<OverpaymentModel> overpaymentsAsOfToday)
    {
        return new PaymentStats(
            Principal: overpaymentsAsOfToday.Sum(o => o.PrincipalReduction),
            Interest: overpaymentsAsOfToday.Sum(o => o.AccruedInterest),
            Total: overpaymentsAsOfToday.Sum(o => o.Amount));
    }

    private static MortgageProgressStats BuildProgress(MortgageModel mortgage, int installmentsPaidCount, decimal principalPaid)
    {
        var installmentsTotalCount = mortgage.TotalInstallments;
        var totalPlannedPrincipal = mortgage.Disbursements.Sum(t => t.Amount);

        return new MortgageProgressStats(
            new ProgressMetric(installmentsPaidCount, installmentsTotalCount),
            new DecimalProgressMetric(principalPaid, totalPlannedPrincipal)
        );
    }
    
    private static NextInstallmentStats BuildNextInstallmentStats(MortgageModel mortgage, IReadOnlyList<ScheduleEntryModel> sortedEntries, DateTime today)
    {
        var nextInstallmentEntry = sortedEntries.FirstOrDefault(e => e.PaymentDate.Date > today && e.InstallmentAmount > 0);
        decimal nextInstallmentAmount = nextInstallmentEntry?.InstallmentAmount ?? 0m;
        decimal? suggestedOverpayment = mortgage.TargetMonthlyPayment.HasValue
            ? NormalizeSuggestedOverpayment(Math.Max(0m, mortgage.TargetMonthlyPayment.Value - nextInstallmentAmount))
            : null;

        DateTime? nextDate = nextInstallmentEntry != null 
            ? ScheduleHelper.GetNearestBusinessDay(nextInstallmentEntry.PaymentDate) 
            : null;
        int? daysLeft = nextDate.HasValue 
            ? (int)(nextDate.Value.Date - today).TotalDays 
            : null;

        var overpaymentRegistered = false;
        if (nextDate.HasValue)
        {
            var maxScanDate = nextDate.Value.Date.AddDays(7);
            overpaymentRegistered = mortgage.Overpayments.Any(o => o.PaymentDate.Date >= nextDate.Value.Date && o.PaymentDate.Date <= maxScanDate);
        }

        return new NextInstallmentStats(nextInstallmentAmount, suggestedOverpayment, nextDate, daysLeft, overpaymentRegistered);
    }

    private static decimal? NormalizeSuggestedOverpayment(decimal? suggestedOverpayment)
    {
        if (!suggestedOverpayment.HasValue)
        {
            return null;
        }

        return Math.Round(suggestedOverpayment.Value / 10m, MidpointRounding.AwayFromZero) * 10m;
    }
}
