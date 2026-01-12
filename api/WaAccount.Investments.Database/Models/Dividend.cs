namespace WaAccount.Investments.Database.Models;

public class Dividend
{
    public Guid Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string Currency { get; set; }
    public decimal Amount { get; set; }

    public decimal ExchangeRate { get; set; }
    public decimal Value { get; set; }
    public DateOnly ValueDate { get; set; }

    public virtual Product Product { get; set; }
}
