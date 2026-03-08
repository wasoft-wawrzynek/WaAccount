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
        int gracePeriodMonths = 0)
    {
        var entries = new List<ScheduleEntry>();
        var annualRate = bankMargin + wiborRate;

        // Annuity installment is calculated only for amortizing installments (after grace period).
        var firstAmortizingInstallment = gracePeriodMonths + 1;
        var amortizingInstallmentsTotal = totalInstallments - gracePeriodMonths;
        var installmentAmount = amortizingInstallmentsTotal > 0
            ? CalculateAnnuityInstallment(outstandingPrincipal, annualRate, amortizingInstallmentsTotal)
            : 0m;

        var currentPrincipal = outstandingPrincipal;
        var currentPaymentDate = previousPaymentDate;

        for (var i = startInstallmentNumber; i <= totalInstallments; i++)
        {
            var nextPaymentDate = GetNextPaymentDate(currentPaymentDate, installmentDay);
            var daysInPeriod = (int)(nextPaymentDate - currentPaymentDate).TotalDays;

            var interest = Math.Round(currentPrincipal * annualRate * daysInPeriod / 365m, 2, MidpointRounding.AwayFromZero);

            bool isGracePeriod = i <= gracePeriodMonths;
            decimal principal;

            if (isGracePeriod)
            {
                principal = 0m;
            }
            else if (i == totalInstallments)
            {
                principal = currentPrincipal;
                installmentAmount = interest + principal;
            }
            else
            {
                // Recalculate the annuity amount when transitioning from the grace period to the
                // first amortizing installment, in case the schedule generation starts mid-grace-period.
                if (i == firstAmortizingInstallment && startInstallmentNumber <= gracePeriodMonths)
                {
                    var remainingAmortizingInstallments = totalInstallments - gracePeriodMonths;
                    installmentAmount = CalculateAnnuityInstallment(currentPrincipal, annualRate, remainingAmortizingInstallments);
                }

                principal = installmentAmount - interest;
                if (principal > currentPrincipal)
                {
                    principal = currentPrincipal;
                    installmentAmount = interest + principal;
                }
            }

            entries.Add(new ScheduleEntry
            {
                MortgageId = mortgageId,
                InstallmentNumber = i,
                PaymentDate = nextPaymentDate,
                OutstandingPrincipal = currentPrincipal,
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
    /// Calculates accrued interest for an overpayment using Actual/365 convention.
    /// </summary>
    public static decimal CalculateAccruedInterest(decimal outstandingPrincipal, decimal annualRate, DateTime previousPaymentDate, DateTime overpaymentDate)
    {
        var days = (int)(overpaymentDate - previousPaymentDate).TotalDays;
        return Math.Round(outstandingPrincipal * annualRate * days / 365m, 2, MidpointRounding.AwayFromZero);
    }

    private static DateTime GetNextPaymentDate(DateTime previousDate, int installmentDay)
    {
        var nextMonth = previousDate.AddMonths(1);
        var daysInMonth = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
        var day = Math.Min(installmentDay, daysInMonth);
        return new DateTime(nextMonth.Year, nextMonth.Month, day, 0, 0, 0, DateTimeKind.Utc);
    }
}
