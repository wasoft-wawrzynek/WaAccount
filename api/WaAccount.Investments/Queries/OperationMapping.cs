using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

internal static class OperationMapping
{
    public static OperationItem ToItem(
        LedgerOperationProjection projection,
        IReadOnlyDictionary<int, OperationAccount> accountLookup)
    {
        var operation = projection.Operation;
        var sourceAccount = ResolveAccount(operation.SourceAccountId, accountLookup);
        var destinationAccount = ResolveAccount(operation.DestinationAccountId, accountLookup);

        return new OperationItem
        {
            Id = operation.Id,
            Type = operation.Type.ToContract(),
            Amount = operation.Amount,
            DestinationAmount = operation.DestinationAmount,
            Date = operation.Date,
            SourceAccount = sourceAccount,
            DestinationAccount = destinationAccount,
            InterestYear = operation.InterestYear,
            Notes = operation.Notes,
            MainBalanceAfter = projection.MainBalanceAfter,
            LoanBalanceAfter = projection.LoanBalanceAfter,
            CreatedAt = operation.CreatedAt,
            UpdatedAt = operation.UpdatedAt
        };
    }

    private static OperationAccount? ResolveAccount(
        int? accountId,
        IReadOnlyDictionary<int, OperationAccount> accountLookup)
    {
        if (!accountId.HasValue)
        {
            return null;
        }

        return accountLookup.TryGetValue(accountId.Value, out var account)
            ? account
            : null;
    }

    public static Dictionary<int, OperationAccount> CreateAccountLookup(IEnumerable<InvestmentAccount> accounts)
    {
        return accounts.ToDictionary(
            item => item.Id,
            item => new OperationAccount
            {
                Id = item.Id,
                Name = item.Name,
                CurrencyCode = item.CurrencyCode
            },
            comparer: EqualityComparer<int>.Default);
    }
}
