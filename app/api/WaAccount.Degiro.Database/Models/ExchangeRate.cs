namespace WaAccount.Degiro.Database.Models;

public class ExchangeRate
{
    public int Id { get; set; }

    public string CurrencyCode { get; set; } = null!;

    public DateTime RateDate { get; set; }

    public DateTime PublishDate { get; set; }

    public decimal Rate { get; set; }
}
