using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Services.Obsolete;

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
    public Operation Operation { get; set; } = null!;

    public int? SourceAccountId { get; set; }

    public int? DestinationAccountId { get; set; }

    public decimal Amount { get; set; }

    public decimal? DestinationAmount { get; set; }

    public decimal MainBalanceAfter { get; set; }

    public decimal? LoanBalanceAfter { get; set; }

    /// <summary>
    /// Balance of <see cref="DestinationAccountId"/> right after this operation, in that account's currency.
    /// Null when the operation has no destination account (e.g. a withdrawal).
    /// </summary>
    public decimal? DestinationAccountBalanceAfter { get; set; }
}
