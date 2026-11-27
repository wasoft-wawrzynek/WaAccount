using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Extensions;

namespace WaAccount.Investments.Services;

internal sealed record OperationEntryView(
    int? SourceAccountId,
    int? DestinationAccountId,
    decimal Amount,
    decimal? DestinationAmount);

internal static class OperationEntryViewResolver
{
    /// <summary>
    /// Describes an operation's entries as source/destination accounts and amounts, the way they are shown to the user.
    /// The operation must be well-formed (<see cref="LedgerState.Build"/> enforces that for every stored operation).
    /// </summary>
    /// <param name="accountsById">The accounts the operation's entries refer to.</param>
    public static OperationEntryView Resolve(Operation operation, IReadOnlyDictionary<int, Account> accountsById)
    {
        var entries = operation.InternalOperationEntries.OrderBy(item => item.Id).ToList();

        switch (operation.Type)
        {
            case OperationType.Transfer:
            {
                var source = entries.First(item => item.Amount < 0);
                var destination = entries.First(item => item.Amount > 0);
                var sameCurrency = accountsById[source.AccountId].HasSameCurrencyAs(accountsById[destination.AccountId]);

                return new OperationEntryView(source.AccountId, destination.AccountId, -source.Amount, sameCurrency ? null : destination.Amount);
            }
            case OperationType.ExternalFlow:
            {
                // Amount is the PLN amount of the flow; DestinationAmount is the account-currency amount of a non-PLN account.
                var externalAmount = operation.ExternalOperationEntries.Single().Amount;
                var isDeposit = externalAmount > 0;
                var entry = entries.First(item => isDeposit ? item.Amount > 0 : item.Amount < 0);
                var destinationAmount = accountsById[entry.AccountId].IsInMainCurrency() ? (decimal?)null : Math.Abs(entry.Amount);

                return isDeposit
                    ? new OperationEntryView(null, entry.AccountId, externalAmount, destinationAmount)
                    : new OperationEntryView(entry.AccountId, null, -externalAmount, destinationAmount);
            }
            case OperationType.IncomeCredit or OperationType.LoanInterestAccrual or OperationType.MarketValuationAdjustment:
            {
                var entry = entries.Single();
                return new OperationEntryView(null, entry.AccountId, entry.Amount, null);
            }
            default:
                throw new InvalidOperationException($"Unsupported operation type '{operation.Type}'.");
        }
    }
}
