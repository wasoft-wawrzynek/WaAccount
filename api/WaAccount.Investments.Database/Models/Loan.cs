namespace WaAccount.Investments.Database.Models;

public class Loan
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string CurrencyCode { get; set; } = null!;

    public int AccountId { get; set; }

    public DateTime StartDate { get; set; }

    public string? Description { get; set; }

    public Account Account { get; set; } = null!;

    public Currency Currency { get; set; } = null!;
}