namespace WaAccount.Investments.Database.Repositories;

/// <summary>New delta for the single internal entry of a market valuation operation.</summary>
public sealed record ValuationDeltaUpdate(int OperationId, decimal Delta);
