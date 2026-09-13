using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetExternalTransactionsQuery(string UserId) : IRequest<IReadOnlyList<ExternalTransaction>>;

public class GetExternalTransactionsQueryHandler(
    IRetirementAccountRepository accountRepository,
    IRetirementTransactionRepository transactionRepository,
    ISelfLoanRepository loanRepository) : IRequestHandler<GetExternalTransactionsQuery, IReadOnlyList<ExternalTransaction>>
{
    public async Task<IReadOnlyList<ExternalTransaction>> Handle(GetExternalTransactionsQuery request, CancellationToken cancellationToken)
    {
        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var accountNames = accounts.ToDictionary(a => a.Id, a => a.Name);

        var loans = await loanRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var loanNames = loans.ToDictionary(l => l.Id, l => l.Name);

        var allTransactions = await transactionRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        return allTransactions
            .Where(t => t.TransactionType is TransactionType.ExternalDeposit or TransactionType.ExternalWithdrawal)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.CreatedAt)
            .Select(t => new ExternalTransaction(
                t.Id,
                t.Date,
                t.TransactionType.ToString(),
                t.AccountId ?? 0,
                t.AccountId.HasValue && accountNames.TryGetValue(t.AccountId.Value, out var an) ? an : string.Empty,
                t.AmountPln,
                t.SelfLoanId,
                t.SelfLoanId.HasValue && loanNames.TryGetValue(t.SelfLoanId.Value, out var ln) ? ln : null,
                t.Note))
            .ToList();
    }
}
