namespace WaAccount.Mortgage.Dto;

public class MortgageSchedule
{
    public int MortgageId { get; set; }
    public string Name { get; set; } = null!;
    public int TotalInstallments { get; set; }
    public List<Disbursement> Disbursements { get; set; } = new();
    public List<ScheduleEntry> Entries { get; set; } = new();
    public List<InterestRateChange> InterestRateChanges { get; set; } = new();
    public List<Overpayment> Overpayments { get; set; } = new();
}
