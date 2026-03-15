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

        var allVersions = await scheduleRepository.GetAllVersionsAsync(query.MortgageId, cancellationToken);
        var orderedVersions = allVersions
            .OrderBy(v => v.CreatedAt)
            .ThenBy(v => v.Id)
            .ToList();

        var today = DateTime.UtcNow.Date;
        var totalLoanAmount = mortgage.Tranches.Sum(t => t.Amount);

        // Build a merged view: for each installment number, keep the entry from the latest
        // version that contains it. This ensures historical installments (before a rate change
        // or overpayment) remain visible alongside the recalculated future ones.
        var mergedByInstallment = new Dictionary<int, Database.Models.ScheduleEntry>();
        foreach (var version in orderedVersions)
        {
            foreach (var entry in version.Entries.OrderBy(e => e.InstallmentNumber))
            {
                mergedByInstallment[entry.InstallmentNumber] = entry;
            }
        }
        var sortedEntries = mergedByInstallment.Values.OrderBy(e => e.InstallmentNumber).ToList();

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
            Tranches = mortgage.Tranches
                .OrderBy(t => t.Id)
                .Select(t => new TrancheDto
                {
                    Id = t.Id,
                    Amount = t.Amount,
                    DisbursementDate = t.DisbursementDate
                }).ToList(),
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
