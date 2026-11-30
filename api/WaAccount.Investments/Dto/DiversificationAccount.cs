namespace WaAccount.Investments.Dto;

public class DiversificationAccount
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string CurrencyCode { get; set; } = string.Empty;

    public decimal Balance { get; set; }

    public decimal? ApproximateBalancePln { get; set; }

    public decimal? ValueForSharePln { get; set; }
}
