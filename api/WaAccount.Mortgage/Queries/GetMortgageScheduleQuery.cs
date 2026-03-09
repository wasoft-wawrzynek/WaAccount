using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Queries;

public record GetMortgageScheduleQuery(int MortgageId, string UserId) : IRequest<MortgageScheduleDto?>;

public class GetMortgageScheduleQueryHandler(
    IMortgageRepository mortgageRepository,
    IScheduleRepository scheduleRepository) : IRequestHandler<GetMortgageScheduleQuery, MortgageScheduleDto?>
{
    public async Task<MortgageScheduleDto?> Handle(GetMortgageScheduleQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var latestVersion = await scheduleRepository.GetLatestVersionAsync(query.MortgageId, cancellationToken);
        if (latestVersion is null)
        {
            return null;
        }

        var today = DateTime.UtcNow.Date;
        var totalLoanAmount = mortgage.Tranches.Sum(t => t.Amount);
        var sortedEntries = latestVersion.Entries.OrderBy(e => e.InstallmentNumber).ToList();

        var paidEntries = sortedEntries.Where(e => e.PaymentDate.Date <= today).ToList();
        var totalPaid = paidEntries.Sum(e => e.PrincipalAmount);

        var firstFutureEntry = sortedEntries.FirstOrDefault(e => e.PaymentDate.Date > today);
        var outstandingPrincipal = firstFutureEntry?.OutstandingPrincipal ?? 0m;

        return new MortgageScheduleDto
        {
            MortgageId = mortgage.Id,
            Name = mortgage.Name,
            TotalInstallments = mortgage.TotalInstallments,
            TotalLoanAmount = totalLoanAmount,
            TotalPaid = totalPaid,
            TotalRemaining = totalLoanAmount - totalPaid,
            OutstandingPrincipal = outstandingPrincipal,
            Entries = sortedEntries.Select(e => new ScheduleEntryDto
            {
                InstallmentNumber = e.InstallmentNumber,
                PaymentDate = e.PaymentDate,
                OutstandingPrincipal = e.OutstandingPrincipal,
                InstallmentAmount = e.InstallmentAmount,
                InterestAmount = e.InterestAmount,
                PrincipalAmount = e.PrincipalAmount,
                DaysInPeriod = e.DaysInPeriod,
                WiborRate = e.WiborRate,
                BankMargin = e.BankMargin,
                TotalRate = e.WiborRate + e.BankMargin,
                IsGracePeriod = e.IsGracePeriod,
                TrancheAmount = e.TrancheAmount
            }).ToList(),
            InterestRateChanges = mortgage.InterestRateChanges
                .OrderBy(c => c.EffectiveDate)
                .Select(c => new InterestRateChangeDto
                {
                    Id = c.Id,
                    NewWiborRate = c.NewWiborRate,
                    EffectiveDate = c.EffectiveDate,
                    CreatedAt = c.CreatedAt
                }).ToList(),
            Overpayments = mortgage.Overpayments
                .OrderBy(o => o.PaymentDate)
                .Select(o => new OverpaymentDto
                {
                    Id = o.Id,
                    Amount = o.Amount,
                    PaymentDate = o.PaymentDate,
                    AccruedInterest = o.AccruedInterest,
                    PrincipalReduction = o.PrincipalReduction,
                    CreatedAt = o.CreatedAt
                }).ToList()
        };
    }
}
