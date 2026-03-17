using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Helpers;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record AddOverpaymentCommand(int MortgageId, string UserId, AddOverpaymentRequest Request) : IRequest;

public class AddOverpaymentCommandHandler(
    IMortgageRepository mortgageRepository,
    IScheduleRepository scheduleRepository,
    IOverpaymentRepository overpaymentRepository,
    ILogger<AddOverpaymentCommandHandler> logger) : IRequestHandler<AddOverpaymentCommand>
{
    public async Task Handle(AddOverpaymentCommand command, CancellationToken cancellationToken)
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
            throw new InvalidOperationException($"No schedule found for mortgage {command.MortgageId}.");
        }

        var overpaymentDate = DateTime.SpecifyKind(command.Request.PaymentDate, DateTimeKind.Utc);

        var pastEntries = mergedEntries
            .Where(e => e.PaymentDate <= overpaymentDate)
            .ToList();

        var lastPastEntry = pastEntries.LastOrDefault();

        var previousPaymentDate = lastPastEntry?.PaymentDate
            ?? DateTime.SpecifyKind(
                mortgage.Tranches.Where(t => t.DisbursementDate.HasValue).Min(t => t.DisbursementDate!.Value),
                DateTimeKind.Utc);

        var outstandingPrincipalBeforeOverpayment = lastPastEntry != null
            ? lastPastEntry.OutstandingPrincipal + lastPastEntry.TrancheAmount - lastPastEntry.PrincipalAmount
            : mergedEntries.First().OutstandingPrincipal;

        var firstFutureEntry = mergedEntries
            .FirstOrDefault(e => e.PaymentDate > overpaymentDate)
            ?? throw new InvalidOperationException("No future installments found after the overpayment date.");

        var currentWibor = firstFutureEntry.WiborRate;
        var annualRate = currentWibor + mortgage.BankMargin;

        var accruedInterest = ScheduleHelper.CalculateInterest(
            outstandingPrincipalBeforeOverpayment,
            annualRate,
            previousPaymentDate,
            overpaymentDate);

        var principalReduction = command.Request.Amount - accruedInterest;
        if (principalReduction <= 0)
        {
            throw new InvalidOperationException("Overpayment amount must exceed the accrued interest.");
        }

        var newOutstandingPrincipal = outstandingPrincipalBeforeOverpayment - principalReduction;
        if (newOutstandingPrincipal <= 0)
        {
            throw new InvalidOperationException("Overpayment exceeds the remaining principal.");
        }

        var overpayment = new Overpayment
        {
            MortgageId = command.MortgageId,
            Amount = command.Request.Amount,
            PaymentDate = overpaymentDate,
            AccruedInterest = accruedInterest,
            PrincipalReduction = principalReduction,
            CreatedAt = DateTime.UtcNow
        };

        var savedOverpayment = await overpaymentRepository.AddAsync(overpayment, cancellationToken);

        var pendingTranches = mortgage.Tranches
            .Where(t => t.DisbursementDate.HasValue && t.DisbursementDate.Value > overpaymentDate)
            .Select(t => (DisbursementDate: DateTime.SpecifyKind(t.DisbursementDate!.Value, DateTimeKind.Utc), Amount: t.Amount))
            .OrderBy(t => t.DisbursementDate)
            .ToList();

        var firstDisbursementDate = DateTime.SpecifyKind(
            mortgage.Tranches.Where(t => t.DisbursementDate.HasValue).Min(t => t.DisbursementDate!.Value),
            DateTimeKind.Utc);
        var effectiveTotalInstallments = ScheduleHelper.GetEffectiveInstallmentCount(
            mortgage.TotalInstallments, firstDisbursementDate, mortgage.InstallmentDay);

        var entries = MortgageScheduleCalculator.GenerateSchedule(
            command.MortgageId,
            newOutstandingPrincipal,
            mortgage.BankMargin,
            currentWibor,
            firstFutureEntry.InstallmentNumber,
            effectiveTotalInstallments,
            overpaymentDate,
            mortgage.InstallmentDay,
            mortgage.GracePeriodMonths,
            pendingTranches);

        var newVersion = new ScheduleVersion
        {
            MortgageId = command.MortgageId,
            Trigger = ScheduleVersionTrigger.Overpayment,
            TriggerOverpaymentId = savedOverpayment.Id,
            CreatedAt = DateTime.UtcNow
        };

        await scheduleRepository.AddVersionAsync(newVersion, entries, cancellationToken);

        logger.LogInformation("Added overpayment of {Amount} to mortgage {MortgageId}, principal reduction: {PrincipalReduction}",
            command.Request.Amount, command.MortgageId, principalReduction);
    }
}
