namespace WaAccount.Investments.Database.Models;

public class SelfLoanTransaction
{
    public int Id { get; set; }
    public int SelfLoanId { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public SelfLoan SelfLoan { get; set; } = null!;
}
