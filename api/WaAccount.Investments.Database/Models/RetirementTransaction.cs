namespace WaAccount.Investments.Database.Models;

public enum TransactionType
{
    ExternalDeposit,
    ExternalWithdrawal,
    InternalTransfer,
    InterestCredit,
    PortfolioValuationSnapshot
}

public class RetirementTransaction
{
    public int Id { get; set; }
    public string UserId { get; set; } = null!;
    public DateTime Date { get; set; }
    public TransactionType TransactionType { get; set; }
    public int? AccountId { get; set; }
    public int? TargetAccountId { get; set; }
    public decimal AmountPln { get; set; }
    public decimal? AmountForeign { get; set; }
    public int? SelfLoanId { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public RetirementAccount? Account { get; set; }
    public RetirementAccount? TargetAccount { get; set; }
    public SelfLoan? SelfLoan { get; set; }
}
