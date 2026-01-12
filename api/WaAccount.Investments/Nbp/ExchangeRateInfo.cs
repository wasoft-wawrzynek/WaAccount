namespace WaAccount.Investments.Nbp;

internal class ExchangeRateInfo
{
    public string Table { get; set; }
    public string Currency { get; set; }
    public string Code { get; set; }
    public ExchangeRate[] Rates { get; set; }
}
