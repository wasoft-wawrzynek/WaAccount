using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetMortgageStatsQuery(int MortgageId, string UserId) : IRequest<MortgageStats?>;

public class GetMortgageStatsQueryHandler(
    IMortgageRepository mortgageRepository,
    IScheduleRepository scheduleRepository) : IRequestHandler<GetMortgageStatsQuery, MortgageStats?>
{
    public async Task<MortgageStats?> Handle(GetMortgageStatsQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var latestVersion = await scheduleRepository.GetLatestVersionAsync(query.MortgageId, cancellationToken);
        var sortedEntries = latestVersion?.Entries
            .OrderBy(e => e.InstallmentNumber)
            .ToList() ?? [];

        var today = DateTime.Today;

        var installmentsAsOfToday = sortedEntries
            .Where(e => e.PaymentDate.Date <= today)
            .ToList();

        var overpaymentsAsOfToday = mortgage.Overpayments
            .Where(o => o.PaymentDate.Date <= today)
            .ToList();

        var totalInstallmentsCost = sortedEntries.Sum(e => e.InstallmentAmount);
        var totalOverpaymentsCost = mortgage.Overpayments.Sum(o => o.Amount);

        var totalInterestAsOfToday =
            installmentsAsOfToday.Sum(e => e.InterestAmount) +
            overpaymentsAsOfToday.Sum(o => o.AccruedInterest);

        var totalInterest =
            sortedEntries.Sum(e => e.InterestAmount) +
            mortgage.Overpayments.Sum(o => o.AccruedInterest);

        var installmentsPaidCount = installmentsAsOfToday.Count;
        var installmentsTotalCount = mortgage.TotalInstallments;
        var installmentsPaidPercentage = installmentsTotalCount == 0
            ? 0m
            : Math.Round((decimal)installmentsPaidCount / installmentsTotalCount * 100m, 2);

        var principalPaidFromInstallments = installmentsAsOfToday.Sum(e => e.PrincipalAmount);
        var overpaymentPrincipalPaid = overpaymentsAsOfToday.Sum(o => o.PrincipalReduction);
        var principalPaid = principalPaidFromInstallments + overpaymentPrincipalPaid;

        var totalPlannedPrincipal = mortgage.Tranches.Sum(t => t.Amount);
        var principalPaidPercentage = totalPlannedPrincipal == 0m
            ? 0m
            : Math.Round(principalPaid / totalPlannedPrincipal * 100m, 2);

        var disbursedAsOfToday = mortgage.Tranches
            .Where(t => t.DisbursementDate.HasValue && t.DisbursementDate.Value.Date <= today)
            .Sum(t => t.Amount);

        var currentBalance = Math.Max(0m, disbursedAsOfToday - principalPaid);

        return new MortgageStats
        {
            AsOfToday = new MortgageStatsAsOfToday
            {
                TotalCost = installmentsAsOfToday.Sum(e => e.InstallmentAmount) + overpaymentsAsOfToday.Sum(o => o.Amount),
                CurrentBalance = currentBalance,
                TotalInterestPaid = totalInterestAsOfToday
            },
            Forecast = new MortgageStatsForecast
            {
                TotalPredictedCost = totalInstallmentsCost + totalOverpaymentsCost,
                TotalInstallmentsCost = totalInstallmentsCost,
                TotalOverpaymentsCost = totalOverpaymentsCost,
                TotalInterest = totalInterest
            },
            Progress = new MortgageStatsProgress
            {
                InstallmentsPaidCount = installmentsPaidCount,
                InstallmentsTotalCount = installmentsTotalCount,
                InstallmentsPaidPercentage = installmentsPaidPercentage,
                PrincipalPaid = principalPaid,
                TotalPlannedPrincipal = totalPlannedPrincipal,
                PrincipalPaidPercentage = principalPaidPercentage
            },
            Overpayments = new MortgageStatsOverpayments
            {
                TotalAmount = overpaymentsAsOfToday.Sum(o => o.Amount),
                InterestPart = overpaymentsAsOfToday.Sum(o => o.AccruedInterest),
                PrincipalPart = overpaymentsAsOfToday.Sum(o => o.PrincipalReduction)
            }
        };
    }
}
