using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetAccountTransactionsQuery(string UserId, int AccountId) : IRequest<IReadOnlyList<TransactionDto>>;

public class GetAccountTransactionsQueryHandler(IRetirementAccountRepository accountRepository, IRetirementTransactionRepository transactionRepository) : IRequestHandler<GetAccountTransactionsQuery, IReadOnlyList<TransactionDto>>
{
    public async Task<IReadOnlyList<TransactionDto>> Handle(GetAccountTransactionsQuery request, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(request.AccountId, request.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {request.AccountId} not found.");

        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var accountNames = accounts.ToDictionary(a => a.Id, a => a.Name);

        var transactions = await transactionRepository.GetByAccountIdAsync(request.AccountId, request.UserId, cancellationToken);

        return transactions.Select(t => MapToDto(t, accountNames)).ToList();
    }

    private static TransactionDto MapToDto(RetirementTransaction t, Dictionary<int, string> accountNames)
    {
        return new TransactionDto(
            t.Id,
            t.Date,
            t.TransactionType.ToString(),
            t.AccountId,
            t.AccountId.HasValue && accountNames.TryGetValue(t.AccountId.Value, out var aName) ? aName : null,
            t.TargetAccountId,
            t.TargetAccountId.HasValue && accountNames.TryGetValue(t.TargetAccountId.Value, out var tName) ? tName : null,
            t.AmountPln,
            t.AmountForeign,
            t.Note
        );
    }
}
