using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Domain;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetProjectedScheduleQuery(int MortgageId, string UserId, decimal MonthlyPayment) : IRequest<ProjectedScheduleResult?>;

public class GetProjectedScheduleQueryHandler(IMortgageRepository mortgageRepository) : IRequestHandler<GetProjectedScheduleQuery, ProjectedScheduleResult?>
{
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

        return new ProjectedScheduleResult(
            FutureInstallments: futureInstallments,
            FutureOverpayments: futureOverpayments,
            EstimatedPayoffDate: estimatedPayoffDate,
            TotalFutureInstallmentCost: futureInstallments.Sum(e => e.InstallmentAmount),
            TotalFutureOverpaymentCost: futureOverpayments.Sum(o => o.Amount),
            TotalFutureInterest: futureInstallments.Sum(e => e.InterestAmount));
    }
}
