namespace WaAccount.Investments.Database.Models;

public class Fee
{
    public Guid Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string Description { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; }

    public decimal ExchangeRate { get; set; }
    public decimal Value { get; set; }
    public DateOnly ValueDate { get; set; }
}
