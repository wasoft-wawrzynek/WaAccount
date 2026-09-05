namespace WaAccount.Investments.Database.Models;

public class SelfLoan
{
    public int Id { get; set; }
    public string UserId { get; set; } = null!;
    public string Name { get; set; } = null!;
    public decimal InterestRatePercent { get; set; } = 2m;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<SelfLoanTransaction> Transactions { get; set; } = new List<SelfLoanTransaction>();
}
