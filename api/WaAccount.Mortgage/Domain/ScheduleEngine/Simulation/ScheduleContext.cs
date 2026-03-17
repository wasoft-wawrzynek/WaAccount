using WaAccount.Mortgage.Domain.ScheduleEngine.Domain;
using WaAccount.Mortgage.Extensions;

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
        var effectiveRate = InterestRateChanges
            .Where(change => change.EffectiveDate <= asOfDate.Normalize())
            .OrderBy(change => change.EffectiveDate)
            .LastOrDefault();

        return effectiveRate?.AnnualInterestRate
            ?? throw new InvalidOperationException($"No interest rate found for date {asOfDate.Normalize():yyyy-MM-dd}.");
    }
}
