namespace WaAccount.Mortgage.Dto;

public class ScheduleEntryDto
{
    public int InstallmentNumber { get; set; }
    public DateTime PaymentDate { get; set; }
    public decimal OutstandingPrincipal { get; set; }
    public decimal InstallmentAmount { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal PrincipalAmount { get; set; }
    public int DaysInPeriod { get; set; }
    public decimal WiborRate { get; set; }
    public decimal BankMargin { get; set; }
    public decimal TotalRate { get; set; }
    public bool IsGracePeriod { get; set; }
    public decimal TrancheAmount { get; set; }
}
