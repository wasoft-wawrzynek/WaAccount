using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

internal static class OperationMapping
{
    public static OperationItem ToItem(LedgerOperationProjection projection, IReadOnlyDictionary<int, string> accountNames)
    {
        var operation = projection.Operation;

        return new OperationItem
        {
            Id = operation.Id,
            Type = operation.Type.ToString(),
            Amount = operation.Amount,
            Date = operation.Date,
            SourceAccountId = operation.SourceAccountId,
            SourceAccountName = operation.SourceAccountId.HasValue && accountNames.TryGetValue(operation.SourceAccountId.Value, out var sourceName)
                ? sourceName
                : null,
            DestinationAccountId = operation.DestinationAccountId,
            DestinationAccountName = operation.DestinationAccountId.HasValue && accountNames.TryGetValue(operation.DestinationAccountId.Value, out var destinationName)
                ? destinationName
                : null,
            InterestYear = operation.InterestYear,
            Notes = operation.Notes,
            MainBalanceAfter = projection.MainBalanceAfter,
            LoanBalanceAfter = projection.LoanBalanceAfter,
            CreatedAt = operation.CreatedAt,
            UpdatedAt = operation.UpdatedAt
        };
    }

    public static Dictionary<int, string> CreateAccountNameLookup(IEnumerable<InvestmentAccount> accounts)
    {
        return accounts.ToDictionary(item => item.Id, item => item.Name, comparer: EqualityComparer<int>.Default);
    }
}
