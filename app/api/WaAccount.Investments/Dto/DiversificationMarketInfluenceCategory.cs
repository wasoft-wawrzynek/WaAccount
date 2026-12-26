namespace WaAccount.Investments.Dto;

public class DiversificationMarketInfluenceCategory
{
    public MarketInfluence MarketInfluence { get; set; }

    public DiversificationCategoryBreakdown Breakdown { get; set; } = new();
}
