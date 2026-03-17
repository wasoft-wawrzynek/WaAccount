using WaAccount.Mortgage.Domain.ScheduleEngine.Domain;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

public class ScheduleContext
{
    public DateTime LoanStartDate { get; set; }
    public int TotalInstallments { get; set; }
    public int GracePeriodMonths { get; set; }
    public int InstallmentDay { get; set; }
    public IReadOnlyList<Disbursement> Disbursements { get; set; } = [];
    public IReadOnlyList<InterestRateChange> InterestRateChanges { get; set; } = [];
    public IReadOnlyList<Overpayment> Overpayments { get; set; } = [];

    /// <summary>
    /// Gets the annual interest rate effective for the specified date.
    /// </summary>
    public decimal GetAnnualRateForDate(DateTime asOfDate)
    {
        var normalizedDate = NormalizeUtcDate(asOfDate);

        var effectiveRate = InterestRateChanges
            .Where(change => change.EffectiveDate <= normalizedDate)
            .OrderBy(change => change.EffectiveDate)
            .LastOrDefault();

        return effectiveRate?.AnnualInterestRate
            ?? throw new InvalidOperationException($"No interest rate found for date {normalizedDate:yyyy-MM-dd}.");
    }

    public static DateTime NormalizeUtcDate(DateTime value) => DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
}
