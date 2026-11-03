namespace WaAccount.Investments.Dto;

public class CreateAccountRequest
{
    public string Name { get; set; } = string.Empty;

    public string Purpose { get; set; } = string.Empty;

    public string CurrencyCode { get; set; } = string.Empty;

    public AccountKind Kind { get; set; }

    public AccountLiquidity Liquidity { get; set; }
}
