using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Services;

public class LedgerState
{
    public decimal MainBalance { get; set; }

    public decimal TotalDeposited { get; set; }

    public decimal TotalWithdrawn { get; set; }

    public decimal TotalLoanDisbursed { get; set; }

    public decimal TotalLoanRepaid { get; set; }

    public decimal TotalInLoans { get; set; }

    public Dictionary<int, decimal> AccountBalances { get; set; } = [];

    public Dictionary<int, decimal> LoanBalances { get; set; } = [];

    public List<LedgerOperationProjection> Operations { get; set; } = [];
}

public class LedgerOperationProjection
{
    public InvestmentOperation Operation { get; set; } = null!;

    public decimal MainBalanceAfter { get; set; }

    public decimal? SourceAccountBalanceAfter { get; set; }

    public decimal? DestinationAccountBalanceAfter { get; set; }

    public decimal? LoanBalanceAfter { get; set; }
}
