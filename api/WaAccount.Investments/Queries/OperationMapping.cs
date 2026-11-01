using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

internal static class OperationMapping
{
    public static OperationItem ToItem(
        LedgerOperationProjection projection,
        IReadOnlyDictionary<int, (string Name, string CurrencyCode)> accountLookup)
    {
        var operation = projection.Operation;
        var sourceAccount = ResolveAccount(operation.SourceAccountId, accountLookup);
        var destinationAccount = ResolveAccount(operation.DestinationAccountId, accountLookup);

        return new OperationItem
        {
            Id = operation.Id,
            Type = operation.Type.ToString(),
            Amount = operation.Amount,
            DestinationAmount = operation.DestinationAmount,
            Date = operation.Date,
            SourceAccountId = operation.SourceAccountId,
            SourceAccountName = sourceAccount?.Name,
            SourceAccountCurrencyCode = sourceAccount?.CurrencyCode,
            DestinationAccountId = operation.DestinationAccountId,
            DestinationAccountName = destinationAccount?.Name,
            DestinationAccountCurrencyCode = destinationAccount?.CurrencyCode,
            InterestYear = operation.InterestYear,
            Notes = operation.Notes,
            MainBalanceAfter = projection.MainBalanceAfter,
            LoanBalanceAfter = projection.LoanBalanceAfter,
            CreatedAt = operation.CreatedAt,
            UpdatedAt = operation.UpdatedAt
        };
    }

    private static (string Name, string CurrencyCode)? ResolveAccount(
        int? accountId,
        IReadOnlyDictionary<int, (string Name, string CurrencyCode)> accountLookup)
    {
        if (!accountId.HasValue)
        {
            return null;
        }

        return accountLookup.TryGetValue(accountId.Value, out var account)
            ? account
            : null;
    }

    public static Dictionary<int, (string Name, string CurrencyCode)> CreateAccountLookup(IEnumerable<InvestmentAccount> accounts)
    {
        return accounts.ToDictionary(
            item => item.Id,
            item => (Name: item.Name, CurrencyCode: item.CurrencyCode),
            comparer: EqualityComparer<int>.Default);
    }
}
