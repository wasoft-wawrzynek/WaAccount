namespace WaAccount.Investments.Database.Models;

public class Transaction
{
    public Guid Id { get; set; }
    public TransactionType Type { get; set; }
    public DateTime BookingTime { get; set; }
    public DateTime RecordDate { get; set; }
    public DateTime CreatedTime { get; set; }
}
