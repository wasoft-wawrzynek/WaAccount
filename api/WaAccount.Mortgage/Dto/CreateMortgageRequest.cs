using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Dto;

public class CreateMortgageTranche
{
    public decimal Amount { get; set; }
    public DateTime DisbursementDate { get; set; }
}

public class CreateMortgageRequest
{
    public string Name { get; set; } = null!;
    public int TotalInstallments { get; set; }
    public int GracePeriodMonths { get; set; }
    public WiborFrequency WiborFrequency { get; set; }
    public decimal BankMargin { get; set; }
    public decimal InitialWiborRate { get; set; }
    public int InstallmentDay { get; set; }
    public List<CreateMortgageTranche> Tranches { get; set; } = new();
}
