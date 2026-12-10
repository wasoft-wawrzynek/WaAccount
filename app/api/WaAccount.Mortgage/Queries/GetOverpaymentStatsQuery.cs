using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetOverpaymentStatsQuery(int MortgageId, string UserId) : IRequest<OverpaymentStats?>;

public class GetOverpaymentStatsQueryHandler(IMortgageRepository mortgageRepository, IScenarioRepository scenarioRepository): IRequestHandler<GetOverpaymentStatsQuery, OverpaymentStats?>
{
    public async Task<OverpaymentStats?> Handle(GetOverpaymentStatsQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var mainScenario = await scenarioRepository.GetMainScenarioAsync(query.MortgageId, cancellationToken);
        var entries = mainScenario?.Entries ?? [];

        var today = DateTime.UtcNow.Date;
        var overpayments = mortgage.Overpayments.Where(o => o.PaymentDate.Date <= today).ToList();
        var installments = entries.Where(e => e.PaymentDate.Date <= today).ToList();

        var firstDisbursementDate = mortgage.Disbursements
            .Where(d => d.DisbursementDate.HasValue)
            .Select(d => d.DisbursementDate!.Value.Date)
            .OrderBy(d => d)
            .FirstOrDefault(today);

        return new OverpaymentStats(
            LastSixMonths: BuildPeriodStats(overpayments, installments, today.AddMonths(-6), today),
            LastYear: BuildPeriodStats(overpayments, installments, today.AddMonths(-12), today),
            AllTime: BuildPeriodStats(overpayments, installments, firstDisbursementDate, today));
    }

    private static OverpaymentPeriodStats BuildPeriodStats(
        IEnumerable<Database.Models.Overpayment> allOverpayments,
        IEnumerable<Database.Models.Installment> allInstallments,
        DateTime periodStart,
        DateTime periodEnd)
    {
        var months = Math.Max(1, CountMonths(periodStart, periodEnd));

        var overpaymentSum = allOverpayments
            .Where(o => o.PaymentDate.Date >= periodStart && o.PaymentDate.Date <= periodEnd)
            .Sum(o => o.Amount);

        var installmentSum = allInstallments
            .Where(e => e.PaymentDate.Date >= periodStart && e.PaymentDate.Date <= periodEnd)
            .Sum(e => e.InstallmentAmount);

        return new OverpaymentPeriodStats(
            AvgOverpayment: Math.Round(overpaymentSum / months, 2),
            AvgTotal: Math.Round((overpaymentSum + installmentSum) / months, 2));
    }

    private static int CountMonths(DateTime from, DateTime to) => (to.Year - from.Year) * 12 + (to.Month - from.Month);
}
