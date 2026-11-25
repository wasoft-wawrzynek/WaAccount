using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services.Obsolete;

namespace WaAccount.Investments.Queries;

internal static class OperationMapping
{
    public static OperationItem ToItem(
        LedgerOperationProjection projection,
        IReadOnlyDictionary<int, OperationAccount> accountLookup)
    {
        var operation = projection.Operation;
        var sourceAccount = ResolveAccount(projection.SourceAccountId, accountLookup);
        var destinationAccount = ResolveAccount(projection.DestinationAccountId, accountLookup);

        return new OperationItem
        {
            Id = operation.Id,
            Type = operation.Type.ToContract(),
            Amount = projection.Amount,
            DestinationAmount = projection.DestinationAmount,
            Date = operation.Date,
            SourceAccount = sourceAccount,
            DestinationAccount = destinationAccount,
            Notes = operation.Description,
            MainBalanceAfter = projection.MainBalanceAfter,
            LoanBalanceAfter = projection.LoanBalanceAfter,
            DestinationAccountBalanceAfter = projection.DestinationAccountBalanceAfter,
            CreatedAt = operation.CreatedAt,
            UpdatedAt = operation.CreatedAt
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

    public static Dictionary<int, OperationAccount> CreateAccountLookup(IEnumerable<Account> accounts) => accounts.ToDictionary(
            item => item.Id,
            item => new OperationAccount
            {
                Id = item.Id,
                Name = item.Name,
                CurrencyCode = item.CurrencyCode,
                Kind = item.AccountType.ToContract()
            },
            comparer: EqualityComparer<int>.Default);
}
