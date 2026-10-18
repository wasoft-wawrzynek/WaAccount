using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

internal static class OperationMapping
{
    public static OperationItem ToItem(LedgerOperationProjection projection, IReadOnlyDictionary<int, string> loanNames)
    {
        var operation = projection.Operation;

        return new OperationItem
        {
            Id = operation.Id,
            Type = operation.Type.ToString(),
            Amount = operation.Amount,
            Date = operation.Date,
            LoanId = operation.LoanId,
            LoanName = operation.LoanId.HasValue && loanNames.TryGetValue(operation.LoanId.Value, out var loanName) ? loanName : null,
            InterestYear = operation.InterestYear,
            Notes = operation.Notes,
            MainBalanceAfter = projection.MainBalanceAfter,
            LoanBalanceAfter = projection.LoanBalanceAfter,
            CreatedAt = operation.CreatedAt,
            UpdatedAt = operation.UpdatedAt
        };
    }

    public static Dictionary<int, string> CreateLoanNameLookup(IEnumerable<Loan> loans)
    {
        return loans.ToDictionary(item => item.Id, item => item.Name, comparer: EqualityComparer<int>.Default);
    }
}
