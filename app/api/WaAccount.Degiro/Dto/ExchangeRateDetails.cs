namespace WaAccount.Degiro.Dto;

public class ExchangeRateDetails
{
    public string CurrencyCode { get; set; } = null!;
	public DateTime RateDate { get; set; }
	public DateTime PublishDate { get; set; }
	public decimal Rate { get; set; }
}
