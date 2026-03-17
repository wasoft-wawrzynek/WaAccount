using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Helpers;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record AddInterestRateChangeCommand(int MortgageId, string UserId, AddInterestRateChangeRequest Request) : IRequest;

public class AddInterestRateChangeCommandHandler(
    IMortgageRepository mortgageRepository,
    IScheduleRepository scheduleRepository,
    IInterestRateChangeRepository interestRateChangeRepository,
    ILogger<AddInterestRateChangeCommandHandler> logger) : IRequestHandler<AddInterestRateChangeCommand>
{
    public async Task Handle(AddInterestRateChangeCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        var allVersions = await scheduleRepository.GetAllVersionsAsync(command.MortgageId, cancellationToken);
        var mergedEntries = allVersions
            .OrderBy(v => v.CreatedAt)
            .ThenBy(v => v.Id)
            .SelectMany(v => v.Entries)
            .GroupBy(e => e.InstallmentNumber)
            .Select(g => g.Last())
            .OrderBy(e => e.InstallmentNumber)
            .ToList();

        if (mergedEntries.Count == 0)
        {
            throw new InvalidOperationException($"No schedule found for mortgage {command.MortgageId}. Record a tranche disbursement first.");
        }

        // Effective date is automatically derived from the WIBOR cycle.
        // Each new rate change occupies the next cycle slot after the latest recorded one.
        var wiborFrequencyMonths = (int)mortgage.WiborFrequency;
        var latestEffectiveDate = mortgage.InterestRateChanges
            .OrderByDescending(r => r.EffectiveDate)
            .Select(r => (DateTime?)r.EffectiveDate)
            .FirstOrDefault()
            ?? mortgage.LoanStartDate;
        var effectiveDate = latestEffectiveDate.AddMonths(wiborFrequencyMonths);
        effectiveDate = DateTime.SpecifyKind(effectiveDate, DateTimeKind.Utc);

        var firstAffectedEntry = mergedEntries
            .FirstOrDefault(e => e.PaymentDate > effectiveDate)
            ?? throw new InvalidOperationException("No future installments found after the computed effective date.");

        // Reuse the already-established period boundary for the first affected installment.
        // This preserves mid-period events (for example overpayments) and prevents
        // double-counting interest when rebuilding a schedule after a rate change.
        var previousPaymentDate = DateTime.SpecifyKind(
            firstAffectedEntry.PaymentDate.AddDays(-firstAffectedEntry.DaysInPeriod),
            DateTimeKind.Utc);

        var interestRateChange = new InterestRateChange
        {
            MortgageId = command.MortgageId,
            NewWiborRate = command.Request.NewWiborRate,
            EffectiveDate = effectiveDate,
            CreatedAt = DateTime.UtcNow
        };

        var savedChange = await interestRateChangeRepository.AddAsync(interestRateChange, cancellationToken);

        var recalculatedOutstandingPrincipal = RecalculateOutstandingPrincipalAtBoundary(
            mergedEntries,
            mortgage,
            savedChange,
            previousPaymentDate,
            firstAffectedEntry.OutstandingPrincipal);

        // OutstandingPrincipal is the balance at the start of the first affected period.
        var firstDisbursementDate = DateTime.SpecifyKind(
            mortgage.Tranches.Where(t => t.DisbursementDate.HasValue).Min(t => t.DisbursementDate!.Value),
            DateTimeKind.Utc);
        var effectiveTotalInstallments = ScheduleHelper.GetEffectiveInstallmentCount(mortgage.TotalInstallments, firstDisbursementDate, mortgage.InstallmentDay);

        var entries = MortgageScheduleCalculator.GenerateSchedule(
            command.MortgageId,
            recalculatedOutstandingPrincipal,
            mortgage.BankMargin,
            command.Request.NewWiborRate,
            firstAffectedEntry.InstallmentNumber,
            effectiveTotalInstallments,
            previousPaymentDate,
            mortgage.InstallmentDay,
            mortgage.GracePeriodMonths);

        var newVersion = new ScheduleVersion
        {
            MortgageId = command.MortgageId,
            Trigger = ScheduleVersionTrigger.InterestRateChange,
            TriggerInterestRateChangeId = savedChange.Id,
            CreatedAt = DateTime.UtcNow
        };

        await scheduleRepository.AddVersionAsync(newVersion, entries, cancellationToken);

        logger.LogInformation("Added interest rate change to mortgage {MortgageId}, new WIBOR: {NewWiborRate}, effective: {EffectiveDate}",
            command.MortgageId, command.Request.NewWiborRate, effectiveDate);
    }

    private static decimal RecalculateOutstandingPrincipalAtBoundary(
        List<ScheduleEntry> mergedEntries,
        WaAccount.Mortgage.Database.Models.Mortgage mortgage,
        InterestRateChange newRateChange,
        DateTime boundaryDate,
        decimal fallbackOutstandingPrincipal)
    {
        var anchorEntry = mergedEntries
            .Where(entry => entry.PaymentDate <= boundaryDate)
            .OrderBy(entry => entry.PaymentDate)
            .ThenBy(entry => entry.InstallmentNumber)
            .LastOrDefault();

        if (anchorEntry is null)
        {
            return Math.Round(fallbackOutstandingPrincipal, 2, MidpointRounding.AwayFromZero);
        }

        var balance = anchorEntry.OutstandingPrincipal + anchorEntry.TrancheAmount - anchorEntry.PrincipalAmount;
        balance = Math.Round(balance, 2, MidpointRounding.AwayFromZero);
        var accrualStart = DateTime.SpecifyKind(anchorEntry.PaymentDate, DateTimeKind.Utc);

        if (accrualStart > boundaryDate)
        {
            return balance;
        }

        var allRateChanges = mortgage.InterestRateChanges
            .Append(newRateChange)
            .OrderBy(change => change.EffectiveDate)
            .ThenBy(change => change.Id)
            .ToList();

        var overpaymentsToReplay = mortgage.Overpayments
            .Where(overpayment => overpayment.PaymentDate.Date >= accrualStart.Date && overpayment.PaymentDate.Date <= boundaryDate.Date)
            .OrderBy(overpayment => overpayment.PaymentDate)
            .ThenBy(overpayment => overpayment.Id)
            .ToList();

        if (overpaymentsToReplay.Count == 0)
        {
            return Math.Round(fallbackOutstandingPrincipal, 2, MidpointRounding.AwayFromZero);
        }

        foreach (var overpayment in overpaymentsToReplay)
        {
            var overpaymentDate = DateTime.SpecifyKind(overpayment.PaymentDate.Date, DateTimeKind.Utc);
            var annualRate = mortgage.BankMargin + GetWiborRateForDate(allRateChanges, overpaymentDate);

            var accruedInterest = ScheduleHelper.CalculateInterest(balance, annualRate, accrualStart, overpaymentDate);
            var principalReduction = Math.Round(overpayment.Amount - accruedInterest, 2, MidpointRounding.AwayFromZero);
            balance = Math.Round(balance - principalReduction, 2, MidpointRounding.AwayFromZero);
            accrualStart = overpaymentDate;
        }

        return balance;
    }

    private static decimal GetWiborRateForDate(IReadOnlyList<InterestRateChange> rateChanges, DateTime asOfDate)
    {
        var effectiveRate = rateChanges
            .Where(change => change.EffectiveDate <= asOfDate)
            .OrderBy(change => change.EffectiveDate)
            .ThenBy(change => change.Id)
            .LastOrDefault();

        return effectiveRate?.NewWiborRate
            ?? throw new InvalidOperationException($"No WIBOR rate found for date {asOfDate:yyyy-MM-dd}.");
    }
}
