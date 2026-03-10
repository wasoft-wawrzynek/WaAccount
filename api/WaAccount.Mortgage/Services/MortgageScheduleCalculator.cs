using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Services;

public class MortgageScheduleCalculator
{
    /// <summary>
    /// Calculates the annuity installment amount.
    /// Formula: A = P * r / (1 - (1+r)^(-n))
    /// where r is the monthly rate and n is the number of remaining installments.
    /// </summary>
    public static decimal CalculateAnnuityInstallment(decimal principal, decimal annualRate, int remainingInstallments)
    {
        if (remainingInstallments == 0)
        {
            return 0m;
        }

        var monthlyRate = annualRate / 12m;

        if (monthlyRate == 0m)
        {
            return Math.Round(principal / remainingInstallments, 2, MidpointRounding.AwayFromZero);
        }

        var power = (double)(1m + monthlyRate);
        var denominator = 1m - (decimal)Math.Pow(power, -remainingInstallments);
        var installment = principal * monthlyRate / denominator;
        return Math.Round(installment, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Generates the full repayment schedule for a mortgage starting from a given point.
    /// Uses Actual/365 day-count convention as used by PKO Bank Polski.
    /// During the grace period, installments cover interest only — the principal is not reduced.
    /// When pending tranches are supplied, they are added to the outstanding balance on their
    /// disbursement date and the annuity is recalculated for the remaining installments.
    /// When <paramref name="targetInstallmentAmount"/> is provided, it is used as the fixed
    /// installment amount instead of computing it via the PMT formula, allowing the app to
    /// reproduce the exact values shown in the bank's schedule.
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
        WiborFrequency wiborFrequency,
        int gracePeriodMonths = 0,
        IReadOnlyList<(DateTime DisbursementDate, decimal Amount)>? pendingTranches = null,
        decimal? targetInstallmentAmount = null)
    {
        var entries = new List<ScheduleEntry>();
        var annualRate = bankMargin + wiborRate;
        var firstAmortizingInstallment = gracePeriodMonths + 1;

        // When the caller provides a bank-sourced installment amount, use it directly.
        // Otherwise compute the initial annuity from the PMT formula.
        var useTargetInstallment = targetInstallmentAmount.HasValue && targetInstallmentAmount.Value > 0m;
        var amortizingInstallmentsFromStart = startInstallmentNumber <= gracePeriodMonths
            ? totalInstallments - gracePeriodMonths
            : totalInstallments - startInstallmentNumber + 1;
        var installmentAmount = useTargetInstallment
            ? targetInstallmentAmount!.Value
            : amortizingInstallmentsFromStart > 0
                ? CalculateAnnuityInstallment(outstandingPrincipal, annualRate, amortizingInstallmentsFromStart)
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
                // When using bank-provided target installment, keep it fixed throughout.
                // When using the PMT formula, recalculate at the first amortizing installment
                // and whenever new tranches arrive and raise the balance.
                if (!useTargetInstallment &&
                    ((i == firstAmortizingInstallment && startInstallmentNumber <= gracePeriodMonths) || trancheTotal > 0))
                {
                    var remainingInstallments = totalInstallments - i + 1;
                    installmentAmount = CalculateAnnuityInstallment(currentPrincipal, annualRate, remainingInstallments);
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
            var days = (int)(periodEnd - periodStart).TotalDays;
            return Math.Round(initialPrincipal * annualRate * days / 365m, 2, MidpointRounding.AwayFromZero);
        }

        var interest = 0m;
        var segmentStart = periodStart;
        var segmentPrincipal = initialPrincipal;

        foreach (var tranche in tranchesInPeriod)
        {
            var segmentDays = (int)(tranche.DisbursementDate - segmentStart).TotalDays;
            interest += segmentPrincipal * annualRate * segmentDays / 365m;
            segmentPrincipal += tranche.Amount;
            segmentStart = tranche.DisbursementDate;
        }

        var finalDays = (int)(periodEnd - segmentStart).TotalDays;
        interest += segmentPrincipal * annualRate * finalDays / 365m;

        return Math.Round(interest, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Calculates accrued interest for an overpayment using Actual/365 convention.
    /// </summary>
    public static decimal CalculateAccruedInterest(decimal outstandingPrincipal, decimal annualRate, DateTime previousPaymentDate, DateTime overpaymentDate)
    {
        var days = (int)(overpaymentDate - previousPaymentDate).TotalDays;
        return Math.Round(outstandingPrincipal * annualRate * days / 365m, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Returns the effective total number of installments used for schedule calculations.
    /// When the first disbursement date falls before the installment day within the same month,
    /// a phantom short-period installment is created and merged into the actual first installment,
    /// resulting in the bank generating one fewer visible installment than the contracted total.
    /// </summary>
    public static int GetEffectiveTotalInstallments(int totalInstallments, DateTime firstDisbursementDate, int installmentDay)
    {
        return firstDisbursementDate.Day < installmentDay
            ? totalInstallments - 1
            : totalInstallments;
    }

    private static DateTime GetNextPaymentDate(DateTime previousDate, int installmentDay)
    {
        var nextMonth = previousDate.AddMonths(1);
        var daysInMonth = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
        var day = Math.Min(installmentDay, daysInMonth);
        return new DateTime(nextMonth.Year, nextMonth.Month, day, 0, 0, 0, DateTimeKind.Utc);
    }
}
