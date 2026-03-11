using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record RecordTrancheDisbursementCommand(int MortgageId, string UserId, RecordTrancheDisbursementRequest Request) : IRequest;

public class RecordTrancheDisbursementCommandHandler(
    IMortgageRepository mortgageRepository,
    ITrancheRepository trancheRepository,
    IScheduleRepository scheduleRepository,
    ILogger<RecordTrancheDisbursementCommandHandler> logger) : IRequestHandler<RecordTrancheDisbursementCommand>
{
    public async Task Handle(RecordTrancheDisbursementCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        var tranche = await trancheRepository.GetByIdAsync(command.Request.TrancheId, command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Tranche {command.Request.TrancheId} not found for mortgage {command.MortgageId}.");

        if (tranche.DisbursementDate.HasValue)
        {
            throw new InvalidOperationException($"Tranche {tranche.Id} has already been recorded as disbursed on {tranche.DisbursementDate:yyyy-MM-dd}.");
        }

        var disbursementDate = DateTime.SpecifyKind(command.Request.DisbursementDate, DateTimeKind.Utc);
        tranche.DisbursementDate = disbursementDate;
        await trancheRepository.UpdateAsync(tranche, cancellationToken);

        var latestVersion = await scheduleRepository.GetLatestVersionAsync(command.MortgageId, cancellationToken);

        decimal outstandingPrincipal;
        int startInstallmentNumber;
        DateTime previousPaymentDate;
        List<(DateTime DisbursementDate, decimal Amount)>? pendingTranches;

        if (latestVersion is null)
        {
            // This is the first tranche being recorded — generate the initial schedule.
            outstandingPrincipal = tranche.Amount;
            startInstallmentNumber = 1;
            previousPaymentDate = disbursementDate;
            pendingTranches = null;
        }
        else
        {
            // Find the last paid entry (PaymentDate <= disbursement date) to determine the
            // current outstanding balance.
            var lastPastEntry = latestVersion.Entries
                .OrderBy(e => e.InstallmentNumber)
                .LastOrDefault(e => e.PaymentDate <= disbursementDate);

            var balanceBeforeTranche = lastPastEntry != null
                ? lastPastEntry.OutstandingPrincipal + lastPastEntry.TrancheAmount - lastPastEntry.PrincipalAmount
                : latestVersion.Entries.OrderBy(e => e.InstallmentNumber).First().OutstandingPrincipal;

            outstandingPrincipal = balanceBeforeTranche;

            var firstFutureEntry = latestVersion.Entries
                .OrderBy(e => e.InstallmentNumber)
                .FirstOrDefault(e => e.PaymentDate > disbursementDate)
                ?? throw new InvalidOperationException("No future installments remain after the disbursement date.");

            startInstallmentNumber = firstFutureEntry.InstallmentNumber;
            previousPaymentDate = lastPastEntry?.PaymentDate ?? firstFutureEntry.PaymentDate.AddMonths(-1);

            pendingTranches =
            [
                (disbursementDate, tranche.Amount)
            ];
        }

        // Determine the current WIBOR rate.
        var currentWibor = latestVersion?.Entries
            .OrderBy(e => e.InstallmentNumber)
            .FirstOrDefault(e => e.PaymentDate > disbursementDate)?.WiborRate
            ?? mortgage.InterestRateChanges
                .OrderByDescending(r => r.EffectiveDate)
                .Select(r => (decimal?)r.NewWiborRate)
                .FirstOrDefault()
            ?? throw new InvalidOperationException("Cannot determine the current WIBOR rate. Ensure an interest rate change has been recorded before disbursing this tranche.");

        var firstDisbursementDate = mortgage.Tranches
            .Where(t => t.DisbursementDate.HasValue)
            .Select(t => DateTime.SpecifyKind(t.DisbursementDate!.Value, DateTimeKind.Utc))
            .Append(disbursementDate)
            .Min();

        var effectiveTotalInstallments = MortgageScheduleCalculator.GetEffectiveTotalInstallments(
            mortgage.TotalInstallments, firstDisbursementDate, mortgage.InstallmentDay);

        var entries = MortgageScheduleCalculator.GenerateSchedule(
            command.MortgageId,
            outstandingPrincipal,
            mortgage.BankMargin,
            currentWibor,
            startInstallmentNumber,
            effectiveTotalInstallments,
            previousPaymentDate,
            mortgage.InstallmentDay,
            mortgage.GracePeriodMonths,
            pendingTranches,
            targetInstallmentAmount: command.Request.TargetInstallmentAmount);

        var newVersion = new ScheduleVersion
        {
            MortgageId = command.MortgageId,
            Trigger = ScheduleVersionTrigger.TrancheDisbursement,
            TriggerTrancheDisbursementId = tranche.Id,
            CreatedAt = DateTime.UtcNow
        };

        await scheduleRepository.AddVersionAsync(newVersion, entries, cancellationToken);

        logger.LogInformation(
            "Recorded tranche {TrancheId} disbursement of {Amount} for mortgage {MortgageId} on {Date}, target installment: {TargetInstallment}",
            tranche.Id, tranche.Amount, command.MortgageId, disbursementDate, command.Request.TargetInstallmentAmount);
    }
}
