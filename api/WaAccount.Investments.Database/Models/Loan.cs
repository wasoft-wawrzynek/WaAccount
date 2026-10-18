namespace WaAccount.Investments.Database.Models;

public class Loan
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Purpose { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;

    public ICollection<InvestmentOperation> Operations { get; set; } = new List<InvestmentOperation>();
}
