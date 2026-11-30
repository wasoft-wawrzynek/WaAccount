namespace WaAccount.Investments.Dto;

public class OperationAccount
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string CurrencyCode { get; set; } = string.Empty;

    public AccountKind Kind { get; set; }
}