namespace WaAccount.Mortgage.Helpers;

public static class ScheduleHelper
{
    private const double DaysInMonth = 30.45;
    private const double DaysInYear = 365.0;

    /// <summary>
    /// Calculates the fixed monthly annuity installment for a given loan balance.
    /// </summary>
    /// <remarks>
    /// The monthly rate is derived as <c>annualRate * 30.45 / 365</c> rather than the naive <c>annualRate / 12</c>.
    /// This matches the convention used by PKO BP, where a month is assumed to have 30.45 days
    /// (i.e. 365.4 days per year, accounting for leap years). Using the standard 365/12 ≈ 30.4167
    /// days per month underestimates each installment by roughly 2.50–4.00 PLN at typical loan balances.
    /// The correct constant was reverse-engineered by comparing computed installments against
    /// real schedule data exported from PKO BP across 23 data points with varying balances,
    /// rates, and remaining installment counts — all matching to within ±0.01 PLN.
    /// </remarks>
    public static decimal CalculateAnnuityInstallment(decimal loanBalance, decimal annualRate, int installments)
    {
        if (loanBalance <= 0m || installments <= 0)
        {
            return 0m;
        }

        if (annualRate == 0)
            return loanBalance / installments;

        var monthlyRate = (double)annualRate * DaysInMonth / DaysInYear;
        var factor = Math.Pow(1 + monthlyRate, installments);

        var installment = loanBalance * (decimal)(monthlyRate * factor / (factor - 1));
        return Math.Round(installment, 2);
    }

    public static decimal CalculateInterest(decimal outstandingPrincipal, decimal annualRate, int days) => Math.Round(outstandingPrincipal * annualRate * days / (decimal)DaysInYear, 2);

    public static decimal CalculateInterest(decimal outstandingPrincipal, decimal annualRate, DateTime previousPayment, DateTime currentPayment)
    {
        var days = (int)(currentPayment - previousPayment).TotalDays;
        return CalculateInterest(outstandingPrincipal, annualRate, days);
    }

    public static DateTime GetNextInstallmentDate(DateTime previousDate, int installmentDay)
    {
        var nextMonth = previousDate.AddMonths(1);
        var daysInMonth = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
        var day = Math.Min(installmentDay, daysInMonth);
        return new DateTime(nextMonth.Year, nextMonth.Month, day, 0, 0, 0, DateTimeKind.Utc);
    }

    public static int GetEffectiveInstallmentCount(int totalInstallments, DateTime firstDisbursementDate, int installmentDay) =>
        firstDisbursementDate.Day < installmentDay
            ? totalInstallments - 1
            : totalInstallments;

    public static DateTime GetNearestBusinessDay(DateTime date) => date.DayOfWeek switch
    {
        DayOfWeek.Saturday => date.AddDays(2),
        DayOfWeek.Sunday => date.AddDays(1),
        _ => date,
    };
}
