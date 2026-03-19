using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Dto;

public class CreateMortgageDisbursement
{
    public decimal Amount { get; set; }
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
    public DateTime LoanStartDate { get; set; }
    public List<CreateMortgageDisbursement> Disbursements { get; set; } = new();
}
