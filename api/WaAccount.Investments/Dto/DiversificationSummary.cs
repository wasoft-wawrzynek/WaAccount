namespace WaAccount.Investments.Dto;

public class DiversificationSummary
{
    public int AccountCount { get; set; }

    public int ValuedAccountCount { get; set; }

    public decimal TotalValuedPln { get; set; }

    public List<DiversificationAvailabilityCategory> AvailabilityCategories { get; set; } = [];

    public List<DiversificationCurrencyCategory> CurrencyCategories { get; set; } = [];

    public List<DiversificationMarketInfluenceCategory> MarketInfluenceCategories { get; set; } = [];

    public List<DiversificationAccount> UnvaluedAccounts { get; set; } = [];
}
