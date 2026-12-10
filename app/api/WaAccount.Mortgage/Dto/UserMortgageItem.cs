namespace WaAccount.Mortgage.Dto;

public class UserMortgageItem
{
    public int MortgageId { get; init; }
    public string Name { get; init; } = null!;
    public string OwnerDisplayName { get; init; } = null!;
    public decimal TotalLoanAmount { get; init; }
    public int TotalInstallments { get; init; }
    public bool IsAssigned { get; init; }
    public bool IsOwner { get; init; }
}
