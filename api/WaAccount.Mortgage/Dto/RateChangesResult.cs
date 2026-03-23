namespace WaAccount.Mortgage.Dto;

public class RateChangesResult
{
    public decimal BankMargin { get; set; }
    public List<InterestRateChange> RateChanges { get; set; } = new();
}
