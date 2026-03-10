namespace WaAccount.Mortgage.Database.Models;

public enum WiborFrequency
{
    Wibor1M = 1,
    Wibor3M = 3,
    Wibor6M = 6
}

public class Mortgage
{
    public int Id { get; set; }
    public string UserId { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int TotalInstallments { get; set; }
    public int GracePeriodMonths { get; set; }
    public WiborFrequency WiborFrequency { get; set; }
    public decimal BankMargin { get; set; }
    public int InstallmentDay { get; set; }
    public DateTime LoanStartDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<MortgageTranche> Tranches { get; set; } = new List<MortgageTranche>();
    public ICollection<ScheduleVersion> ScheduleVersions { get; set; } = new List<ScheduleVersion>();
    public ICollection<InterestRateChange> InterestRateChanges { get; set; } = new List<InterestRateChange>();
    public ICollection<Overpayment> Overpayments { get; set; } = new List<Overpayment>();
}
