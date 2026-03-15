using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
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

        var previousEntry = mergedEntries
            .LastOrDefault(e => e.PaymentDate <= effectiveDate);

        var previousPaymentDate = previousEntry?.PaymentDate
            ?? DateTime.SpecifyKind(mortgage.Tranches.Where(t => t.DisbursementDate.HasValue).Min(t => t.DisbursementDate!.Value), DateTimeKind.Utc);

        var interestRateChange = new InterestRateChange
        {
            MortgageId = command.MortgageId,
            NewWiborRate = command.Request.NewWiborRate,
            EffectiveDate = effectiveDate,
            CreatedAt = DateTime.UtcNow
        };

        var savedChange = await interestRateChangeRepository.AddAsync(interestRateChange, cancellationToken);

        // OutstandingPrincipal is the balance at the start of the first affected period.
        var firstDisbursementDate = DateTime.SpecifyKind(
            mortgage.Tranches.Where(t => t.DisbursementDate.HasValue).Min(t => t.DisbursementDate!.Value),
            DateTimeKind.Utc);
        var effectiveTotalInstallments = MortgageScheduleCalculator.GetEffectiveTotalInstallments(
            mortgage.TotalInstallments, firstDisbursementDate, mortgage.InstallmentDay);

        var entries = MortgageScheduleCalculator.GenerateSchedule(
            command.MortgageId,
            firstAffectedEntry.OutstandingPrincipal,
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
}
