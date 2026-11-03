namespace WaAccount.Investments.Services;

public class AccountBalancePlnValuation
{
    public required Dictionary<int, decimal?> ApproximateBalancePlnByAccountId { get; init; }

    public decimal MainBalanceWithEstimatedPln { get; init; }
}