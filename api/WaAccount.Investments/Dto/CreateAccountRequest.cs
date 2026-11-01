namespace WaAccount.Investments.Dto;

public class CreateAccountRequest
{
    public string Name { get; set; } = string.Empty;

    public string Purpose { get; set; } = string.Empty;

    public string CurrencyCode { get; set; } = string.Empty;

    public string Kind { get; set; } = string.Empty;

    public string Liquidity { get; set; } = string.Empty;
}
