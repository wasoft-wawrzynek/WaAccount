namespace WaAccount.Degiro.Domain.Models;

/// <summary>
/// Result of a loss carryforward calculation for a single prior-year loss within a given year.
/// </summary>
public class LossCarryforward
{
    public int LossYear { get; init; }
    public decimal LossAmountPln { get; init; }
    public decimal AlreadySettledPln { get; init; }
    public decimal SettledThisYearPln { get; init; }
}
