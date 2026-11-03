namespace WaAccount.Investments.Dto;

public class AccountDetails
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Purpose { get; set; } = string.Empty;

    public string CurrencyCode { get; set; } = string.Empty;

    public string Kind { get; set; } = string.Empty;

    public string Liquidity { get; set; } = string.Empty;

    public bool IsArchived { get; set; }

    public decimal Balance { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<OperationItem> Operations { get; set; } = [];
}
