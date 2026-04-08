using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Domain;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetProjectedScheduleQuery(int MortgageId, string UserId, decimal MonthlyPayment) : IRequest<ProjectedScheduleResult?>;

public class GetProjectedScheduleQueryHandler(IMortgageRepository mortgageRepository) : IRequestHandler<GetProjectedScheduleQuery, ProjectedScheduleResult?>
{
    private const decimal BalanceMilestoneStep = 100_000m;

    public async Task<ProjectedScheduleResult?> Handle(GetProjectedScheduleQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var today = DateTime.UtcNow.Date;

        var context = ScheduleContextBuilder.FromDatabase()
            .FromMortgage(mortgage)
            .Build();

        context.Projection = new ProjectionConfig(query.MonthlyPayment, today);

        var result = new ScheduleGenerator().Generate(context);

        var futureInstallments = result.Entries
            .Where(e => e.PaymentDate.Date > today && e.Payment.InstallmentAmount > 0)
            .OrderBy(e => e.InstallmentNumber)
            .Select(e => new Installment
            {
                InstallmentNumber = e.InstallmentNumber,
                PaymentDate = e.PaymentDate,
                BalanceBefore = e.BalanceBefore,
                InstallmentAmount = e.Payment.InstallmentAmount,
                InterestAmount = e.Payment.InterestAmount,
                PrincipalAmount = e.Payment.PrincipalAmount,
                WiborRate = e.AnnualInterestRate - mortgage.BankMargin,
                BankMargin = mortgage.BankMargin,
                TotalRate = e.AnnualInterestRate,
                IsGracePeriod = e.IsGracePeriod,
            })
            .ToList();

        var futureOverpayments = result.OverpaymentBreakdowns
            .Where(o => o.PaymentDate.Date > today)
            .OrderBy(o => o.PaymentDate)
            .Select(o => new Overpayment
            {
                Id = 0,
                PaymentDate = o.PaymentDate,
                Amount = o.AccruedInterest + o.PrincipalReduction,
                AccruedInterest = o.AccruedInterest,
                PrincipalReduction = o.PrincipalReduction,
            })
            .ToList();

        var estimatedPayoffDate = futureInstallments.Count > 0
            ? futureInstallments[^1].PaymentDate
            : (DateTime?)null;

        var currentBalance = CalculateCurrentBalance(mortgage, result.Entries, today);
        var balanceMilestones = BuildBalanceMilestones(currentBalance, futureInstallments, futureOverpayments);

        return new ProjectedScheduleResult(
            FutureInstallments: futureInstallments,
            FutureOverpayments: futureOverpayments,
            BalanceMilestones: balanceMilestones,
            EstimatedPayoffDate: estimatedPayoffDate,
            TotalFutureInstallmentCost: futureInstallments.Sum(e => e.InstallmentAmount),
            TotalFutureOverpaymentCost: futureOverpayments.Sum(o => o.Amount),
            TotalFutureInterest: futureInstallments.Sum(e => e.InterestAmount));
    }

    private static decimal CalculateCurrentBalance(Database.Models.Mortgage mortgage, IEnumerable<Domain.Models.Installment> generatedEntries, DateTime today)
    {
        var disbursedAsOfToday = mortgage.Disbursements
            .Where(disbursement => disbursement.DisbursementDate.HasValue && disbursement.DisbursementDate.Value.Date <= today)
            .Sum(disbursement => disbursement.Amount);

        var principalPaidFromInstallments = generatedEntries
            .Where(entry => entry.PaymentDate.Date <= today)
            .Sum(entry => entry.Payment.PrincipalAmount);

        var principalPaidFromOverpayments = mortgage.Overpayments
            .Where(overpayment => overpayment.PaymentDate.Date <= today)
            .Sum(overpayment => overpayment.PrincipalReduction);

        return Math.Max(0m, disbursedAsOfToday - principalPaidFromInstallments - principalPaidFromOverpayments);
    }

    private static List<BalanceMilestone> BuildBalanceMilestones(decimal currentBalance, IEnumerable<Installment> futureInstallments, IEnumerable<Overpayment> futureOverpayments)
    {
        var nextThreshold = Math.Floor(currentBalance / BalanceMilestoneStep) * BalanceMilestoneStep;
        if (nextThreshold <= 0)
        {
            return [];
        }

        var repaymentEvents = futureInstallments
            .Select(installment => new BalanceReductionEvent(installment.PaymentDate, 0, installment.PrincipalAmount))
            .Concat(futureOverpayments.Select(overpayment => new BalanceReductionEvent(overpayment.PaymentDate, 1, overpayment.PrincipalReduction)))
            .OrderBy(repaymentEvent => repaymentEvent.PaymentDate)
            .ThenBy(repaymentEvent => repaymentEvent.Order)
            .ToList();

        var milestones = new List<BalanceMilestone>();
        var remainingBalance = currentBalance;

        foreach (var repaymentEvent in repaymentEvents)
        {
            if (remainingBalance <= 0m || nextThreshold <= 0m)
            {
                break;
            }

            if (repaymentEvent.PrincipalReduction <= 0m)
            {
                continue;
            }

            var nextBalance = Math.Max(0m, Math.Round(remainingBalance - repaymentEvent.PrincipalReduction, 2, MidpointRounding.AwayFromZero));

            while (nextThreshold > 0m && remainingBalance >= nextThreshold && nextBalance < nextThreshold)
            {
                milestones.Add(new BalanceMilestone(nextThreshold, repaymentEvent.PaymentDate));
                nextThreshold -= BalanceMilestoneStep;
            }

            remainingBalance = nextBalance;
        }

        return milestones;
    }

    private sealed record BalanceReductionEvent(DateTime PaymentDate, int Order, decimal PrincipalReduction);
}
