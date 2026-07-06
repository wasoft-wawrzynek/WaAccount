namespace WaAccount.Mortgage.Database.Models;

public class Mortgage
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int TotalInstallments { get; set; }
    public int GracePeriodMonths { get; set; }
    public WiborFrequency WiborFrequency { get; set; }
    public decimal BankMargin { get; set; }
    public int InstallmentDay { get; set; }
    public decimal? TargetMonthlyPayment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User Owner { get; set; } = null!;
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Disbursement> Disbursements { get; set; } = new List<Disbursement>();
    public ICollection<Scenario> Scenarios { get; set; } = new List<Scenario>();
    public ICollection<InterestRateChange> InterestRateChanges { get; set; } = new List<InterestRateChange>();
    public ICollection<Overpayment> Overpayments { get; set; } = new List<Overpayment>();
}
