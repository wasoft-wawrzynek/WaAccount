using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Services;

public class MortgageScheduleCalculator
{
    /// <summary>
    /// Generates the full repayment schedule for a mortgage starting from a given point.
    /// Uses Actual/365 day-count convention as used by PKO Bank Polski.
    /// During the grace period, installments cover interest only — the principal is not reduced.
    /// When pending tranches are supplied, they are added to the outstanding balance on their
    /// disbursement date and the annuity is recalculated for the remaining installments.
    /// </summary>
    public static List<ScheduleEntry> GenerateSchedule(
        int mortgageId,
        decimal outstandingPrincipal,
        decimal bankMargin,
        decimal wiborRate,
        int startInstallmentNumber,
        int totalInstallments,
        DateTime previousPaymentDate,
        int installmentDay,
        int gracePeriodMonths = 0,
        IReadOnlyList<(DateTime DisbursementDate, decimal Amount)>? pendingTranches = null)
    {
        var entries = new List<ScheduleEntry>();
        var annualRate = bankMargin + wiborRate;
        var firstAmortizingInstallment = gracePeriodMonths + 1;

        var amortizingInstallmentsFromStart = startInstallmentNumber <= gracePeriodMonths
            ? totalInstallments - gracePeriodMonths
            : totalInstallments - startInstallmentNumber + 1;
        var installmentAmount = amortizingInstallmentsFromStart > 0
            ? ScheduleHelper.CalculateAnnuityInstallment(outstandingPrincipal, annualRate, amortizingInstallmentsFromStart)
            : 0m;

        var currentPrincipal = outstandingPrincipal;
        var currentPaymentDate = previousPaymentDate;

        for (var i = startInstallmentNumber; i <= totalInstallments; i++)
        {
            var nextPaymentDate = GetNextPaymentDate(currentPaymentDate, installmentDay);
            var daysInPeriod = (int)(nextPaymentDate - currentPaymentDate).TotalDays;

            // Identify tranches disbursed within this installment period.
            var tranchesInPeriod = pendingTranches?
                .Where(t => t.DisbursementDate > currentPaymentDate && t.DisbursementDate <= nextPaymentDate)
                .OrderBy(t => t.DisbursementDate)
                .ToList() ?? new List<(DateTime, decimal)>();

            var trancheTotal = tranchesInPeriod.Sum(t => t.Amount);
            var balanceAtPeriodStart = currentPrincipal;

            // Interest is calculated with segmented periods when tranches arrive mid-period.
            var interest = CalculateSegmentedInterest(currentPrincipal, annualRate, currentPaymentDate, nextPaymentDate, tranchesInPeriod);

            // Apply tranche additions to the running principal.
            currentPrincipal += trancheTotal;

            bool isGracePeriod = i <= gracePeriodMonths;
            decimal principal;

            if (isGracePeriod)
            {
                principal = 0m;
            }
            else
            {
                if ((i == firstAmortizingInstallment && startInstallmentNumber <= gracePeriodMonths) || trancheTotal > 0)
                {
                    var remainingInstallments = totalInstallments - i + 1;
                    installmentAmount = ScheduleHelper.CalculateAnnuityInstallment(currentPrincipal, annualRate, remainingInstallments);
                }

                if (i == totalInstallments)
                {
                    principal = currentPrincipal;
                    installmentAmount = interest + principal;
                }
                else
                {
                    principal = installmentAmount - interest;
                    if (principal > currentPrincipal)
                    {
                        principal = currentPrincipal;
                        installmentAmount = interest + principal;
                    }
                }
            }

            entries.Add(new ScheduleEntry
            {
                MortgageId = mortgageId,
                InstallmentNumber = i,
                PaymentDate = nextPaymentDate,
                OutstandingPrincipal = balanceAtPeriodStart,
                TrancheAmount = trancheTotal,
                InstallmentAmount = isGracePeriod ? interest : installmentAmount,
                InterestAmount = interest,
                PrincipalAmount = principal,
                DaysInPeriod = daysInPeriod,
                WiborRate = wiborRate,
                BankMargin = bankMargin,
                IsGracePeriod = isGracePeriod
            });

            currentPrincipal -= principal;
            currentPaymentDate = nextPaymentDate;

            if (currentPrincipal <= 0)
            {
                break;
            }
        }

        return entries;
    }

    /// <summary>
    /// Calculates interest for a period, splitting at each tranche disbursement date so that
    /// newly added principal accrues interest only from its disbursement date onwards.
    /// Uses the Actual/365 day-count convention.
    /// </summary>
    private static decimal CalculateSegmentedInterest(
        decimal initialPrincipal,
        decimal annualRate,
        DateTime periodStart,
        DateTime periodEnd,
        IReadOnlyList<(DateTime DisbursementDate, decimal Amount)> tranchesInPeriod)
    {
        if (tranchesInPeriod.Count == 0)
        {
            return ScheduleHelper.CalculateInterest(initialPrincipal, annualRate, periodStart, periodEnd);
        }

        var interest = 0m;
        var segmentStart = periodStart;
        var segmentPrincipal = initialPrincipal;

        foreach (var tranche in tranchesInPeriod)
        {
            interest += ScheduleHelper.CalculateInterest(segmentPrincipal, annualRate, segmentStart, tranche.DisbursementDate);
            segmentPrincipal += tranche.Amount;
            segmentStart = tranche.DisbursementDate;
        }

        interest += ScheduleHelper.CalculateInterest(segmentPrincipal, annualRate, segmentStart, periodEnd);

        return Math.Round(interest, 2, MidpointRounding.AwayFromZero);
    }

    
    private static DateTime GetNextPaymentDate(DateTime previousDate, int installmentDay)
    {
        var nextMonth = previousDate.AddMonths(1);
        var daysInMonth = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
        var day = Math.Min(installmentDay, daysInMonth);
        return new DateTime(nextMonth.Year, nextMonth.Month, day, 0, 0, 0, DateTimeKind.Utc);
    }
}
