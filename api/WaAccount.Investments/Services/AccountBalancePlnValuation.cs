namespace WaAccount.Investments.Services;

public class AccountBalancePlnValuation
{
    public required Dictionary<int, decimal?> AccountBalances { get; init; }

    public decimal MainBalance { get; init; }
}