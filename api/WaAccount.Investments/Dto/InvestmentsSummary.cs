namespace WaAccount.Investments.Dto;

public class InvestmentsSummary
{
    public decimal MainBalance { get; set; }

    public decimal MainBalanceWithEstimatedPln { get; set; }

    public decimal TotalDeposited { get; set; }

    public decimal TotalWithdrawn { get; set; }

    public decimal TotalLoanDisbursed { get; set; }

    public decimal TotalLoanRepaid { get; set; }

    public decimal TotalInLoans { get; set; }

    public int ActiveLoans { get; set; }

    public int TotalLoans { get; set; }
}
