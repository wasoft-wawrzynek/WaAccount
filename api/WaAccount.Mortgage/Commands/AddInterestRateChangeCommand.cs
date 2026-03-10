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

        var latestVersion = await scheduleRepository.GetLatestVersionAsync(command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"No schedule found for mortgage {command.MortgageId}.");

        var effectiveDate = DateTime.SpecifyKind(command.Request.EffectiveDate, DateTimeKind.Utc);

        var firstAffectedEntry = latestVersion.Entries
            .OrderBy(e => e.InstallmentNumber)
            .FirstOrDefault(e => e.PaymentDate > effectiveDate)
            ?? throw new InvalidOperationException("No future installments found after the effective date.");

        var previousEntry = latestVersion.Entries
            .OrderBy(e => e.InstallmentNumber)
            .LastOrDefault(e => e.PaymentDate <= effectiveDate);

        var previousPaymentDate = previousEntry?.PaymentDate
            ?? DateTime.SpecifyKind(mortgage.Tranches.Min(t => t.DisbursementDate), DateTimeKind.Utc);

        var interestRateChange = new InterestRateChange
        {
            MortgageId = command.MortgageId,
            NewWiborRate = command.Request.NewWiborRate,
            EffectiveDate = effectiveDate,
            CreatedAt = DateTime.UtcNow
        };

        var savedChange = await interestRateChangeRepository.AddAsync(interestRateChange, cancellationToken);

        // OutstandingPrincipal is the balance at the start of the first affected period (before any
        // tranche disbursed in that period). Pending tranches with DisbursementDate > previousPaymentDate
        // are re-applied by the calculator mid-period, so the tranche is not double-counted here.
        var pendingTranches = mortgage.Tranches
            .Select(t => (DisbursementDate: DateTime.SpecifyKind(t.DisbursementDate, DateTimeKind.Utc), Amount: t.Amount))
            .Where(t => t.DisbursementDate > previousPaymentDate)
            .OrderBy(t => t.DisbursementDate)
            .ToList();

        var firstDisbursementDate = DateTime.SpecifyKind(mortgage.Tranches.Min(t => t.DisbursementDate), DateTimeKind.Utc);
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
            mortgage.WiborFrequency,
            mortgage.GracePeriodMonths,
            pendingTranches);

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
