using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetAccountTransactionsQuery(string UserId, int AccountId) : IRequest<IReadOnlyList<Transaction>>;

public class GetAccountTransactionsQueryHandler(
    IRetirementAccountRepository accountRepository,
    IRetirementTransactionRepository transactionRepository,
    ISelfLoanRepository loanRepository) : IRequestHandler<GetAccountTransactionsQuery, IReadOnlyList<Transaction>>
{
    public async Task<IReadOnlyList<Transaction>> Handle(GetAccountTransactionsQuery request, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(request.AccountId, request.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {request.AccountId} not found.");

        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var accountNames = accounts.ToDictionary(a => a.Id, a => a.Name);

        var loans = await loanRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var loanNames = loans.ToDictionary(l => l.Id, l => l.Name);

        var transactions = await transactionRepository.GetByAccountIdAsync(request.AccountId, request.UserId, cancellationToken);

        return transactions.Select(t => MapToDto(t, accountNames, loanNames)).ToList();
    }

    private static Transaction MapToDto(RetirementTransaction t, Dictionary<int, string> accountNames, Dictionary<int, string> loanNames)
    {
        return new Transaction(
            t.Id,
            t.Date,
            t.TransactionType.ToString(),
            t.AccountId,
            t.AccountId.HasValue && accountNames.TryGetValue(t.AccountId.Value, out var aName) ? aName : null,
            t.TargetAccountId,
            t.TargetAccountId.HasValue && accountNames.TryGetValue(t.TargetAccountId.Value, out var tName) ? tName : null,
            t.AmountPln,
            t.AmountForeign,
            t.SelfLoanId,
            t.SelfLoanId.HasValue && loanNames.TryGetValue(t.SelfLoanId.Value, out var lName) ? lName : null,
            t.Note
        );
    }
}
