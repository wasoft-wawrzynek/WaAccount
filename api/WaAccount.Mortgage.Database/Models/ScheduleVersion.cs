namespace WaAccount.Mortgage.Database.Models;

public enum ScheduleVersionTrigger
{
    Initial = 1,
    InterestRateChange = 2,
    Overpayment = 3,
    TrancheDisbursement = 4
}

public class ScheduleVersion
{
    public int Id { get; set; }
    public int MortgageId { get; set; }
    public ScheduleVersionTrigger Trigger { get; set; }
    public int? TriggerInterestRateChangeId { get; set; }
    public int? TriggerOverpaymentId { get; set; }
    public int? TriggerTrancheDisbursementId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Mortgage Mortgage { get; set; } = null!;
    public InterestRateChange? TriggerInterestRateChange { get; set; }
    public Overpayment? TriggerOverpayment { get; set; }
    public MortgageTranche? TriggerTrancheDisbursement { get; set; }
    public ICollection<ScheduleEntry> Entries { get; set; } = new List<ScheduleEntry>();
}
