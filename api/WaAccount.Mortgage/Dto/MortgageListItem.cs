namespace WaAccount.Mortgage.Dto;

public class MortgageListItem
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public int TotalInstallments { get; set; }
    public decimal TotalLoanAmount { get; set; }
    public DateTime CreatedAt { get; set; }
}
