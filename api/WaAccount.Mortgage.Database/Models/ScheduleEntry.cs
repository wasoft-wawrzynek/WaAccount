namespace WaAccount.Mortgage.Database.Models;

public class ScheduleEntry
{
    public int Id { get; set; }
    public int ScheduleVersionId { get; set; }
    public int MortgageId { get; set; }
    public int InstallmentNumber { get; set; }
    public DateTime PaymentDate { get; set; }
    public decimal OutstandingPrincipal { get; set; }
    public decimal InstallmentAmount { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal PrincipalAmount { get; set; }
    public int DaysInPeriod { get; set; }
    public decimal WiborRate { get; set; }
    public decimal BankMargin { get; set; }
    public bool IsGracePeriod { get; set; }

    public ScheduleVersion ScheduleVersion { get; set; } = null!;
}
