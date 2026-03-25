using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using MortgageModel = WaAccount.Mortgage.Database.Models.Mortgage;
using OverpaymentModel = WaAccount.Mortgage.Database.Models.Overpayment;
using ScheduleEntryModel = WaAccount.Mortgage.Database.Models.Installment;

namespace WaAccount.Mortgage.Queries;

public record GetMortgageStatsQuery(int MortgageId, string UserId) : IRequest<MortgageStats?>;

public class GetMortgageStatsQueryHandler(IMortgageRepository mortgageRepository, IScenarioRepository scheduleRepository) : IRequestHandler<GetMortgageStatsQuery, MortgageStats?>
{
    public async Task<MortgageStats?> Handle(GetMortgageStatsQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var latestVersion = await scheduleRepository.GetMainScenarioAsync(query.MortgageId, cancellationToken);
        var sortedEntries = latestVersion?.Entries.OrderBy(e => e.InstallmentNumber).ToList() ?? [];

        var today = DateTime.Today;

        var installmentsAsOfToday = sortedEntries.Where(e => e.PaymentDate.Date <= today).ToList();
        var overpaymentsAsOfToday = mortgage.Overpayments.Where(o => o.PaymentDate.Date <= today).ToList();

        var principalPaid = CalculatePrincipalPaid(installmentsAsOfToday, overpaymentsAsOfToday);
        var currentBalance = CalculateCurrentBalance(mortgage, principalPaid, today);

        var costs = BuildCosts(mortgage, sortedEntries, installmentsAsOfToday, currentBalance);
        var progress = BuildProgress(mortgage, installmentsAsOfToday.Count, principalPaid);

        return new MortgageStats(costs, progress);
    }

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

    private static CostStats BuildCosts(MortgageModel mortgage, IEnumerable<ScheduleEntryModel> sortedEntries, IEnumerable<ScheduleEntryModel> installmentsAsOfToday, decimal currentBalance)
    {
        return new CostStats(
            CurrentBalance: currentBalance,
            CurrentOverpayments: BuildCurrentOverpayments(mortgage),
            CurrentInstallments: BuildCurrentInstallments(installmentsAsOfToday),
            PredictedInstallments: BuildPredictedInstallments(sortedEntries));
    }

    private static PaymentStats BuildCurrentInstallments(IEnumerable<ScheduleEntryModel> installmentsAsOfToday)
    {
        return new PaymentStats(
            Principal: installmentsAsOfToday.Sum(e => e.PrincipalAmount),
            Interest: installmentsAsOfToday.Sum(e => e.InterestAmount),
            Total: installmentsAsOfToday.Sum(e => e.InstallmentAmount));
    }

    private static PaymentStats BuildPredictedInstallments(IEnumerable<ScheduleEntryModel> sortedEntries)
    {
        return new PaymentStats(
            Principal: sortedEntries.Sum(e => e.PrincipalAmount),
            Interest: sortedEntries.Sum(e => e.InterestAmount),
            Total: sortedEntries.Sum(e => e.InstallmentAmount));
    }

    private static PaymentStats BuildCurrentOverpayments(MortgageModel mortgage)
    {
        return new PaymentStats(
            Principal: mortgage.Overpayments.Sum(o => o.PrincipalReduction),
            Interest: mortgage.Overpayments.Sum(o => o.AccruedInterest),
            Total: mortgage.Overpayments.Sum(o => o.Amount));
    }

    private static ProgressStats BuildProgress(MortgageModel mortgage, int installmentsPaidCount, decimal principalPaid)
    {
        var installmentsTotalCount = mortgage.TotalInstallments;
        var totalPlannedPrincipal = mortgage.Disbursements.Sum(t => t.Amount);

        return new ProgressStats(
            InstallmentsPaid: installmentsPaidCount,
            InstallmentsTotal: installmentsTotalCount,
            PrincipalPaid: principalPaid,
            PrincipalTotal: totalPlannedPrincipal);
    }
}
