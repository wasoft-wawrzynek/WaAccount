namespace WaAccount.Mortgage.Domain.ScheduleEngine.Domain;

public class ScheduleContext
{
    public DateTime LoanStartDate { get; set; }
    public int TotalInstallments { get; set; }
    public int GracePeriodMonths { get; set; }
    public int InstallmentDay { get; set; }
    public int WiborFrequencyMonths { get; set; }
    public decimal BankMargin { get; set; }
    public IReadOnlyList<Disbursement> Disbursements { get; set; } = [];
    public IReadOnlyList<InterestRateChange> InterestRateChanges { get; set; } = [];
    public IReadOnlyList<Overpayment> Overpayments { get; set; } = [];

    public decimal GetWiborRateForDate(DateTime asOfDate)
    {
        var normalizedDate = NormalizeUtcDate(asOfDate);

        var effectiveRate = InterestRateChanges
            .Where(change => change.EffectiveDate <= normalizedDate)
            .OrderBy(change => change.EffectiveDate)
            .LastOrDefault();

        return effectiveRate?.NewWiborRate
            ?? throw new InvalidOperationException($"No WIBOR rate found for date {normalizedDate:yyyy-MM-dd}.");
    }

    public static DateTime NormalizeUtcDate(DateTime value) => DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
}
