namespace WaAccount.Mortgage.Dto;

public class MortgageScheduleDto
{
    public int MortgageId { get; set; }
    public string Name { get; set; } = null!;
    public int TotalInstallments { get; set; }
    public List<TrancheDto> Tranches { get; set; } = new();
    public List<ScheduleEntryDto> Entries { get; set; } = new();
    public List<InterestRateChangeDto> InterestRateChanges { get; set; } = new();
    public List<OverpaymentDto> Overpayments { get; set; } = new();
}
