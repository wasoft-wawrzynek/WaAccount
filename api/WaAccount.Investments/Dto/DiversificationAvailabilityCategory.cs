namespace WaAccount.Investments.Dto;

public class DiversificationAvailabilityCategory
{
    public AccountLiquidity Liquidity { get; set; }

    public DiversificationCategoryBreakdown Breakdown { get; set; } = new();
}
