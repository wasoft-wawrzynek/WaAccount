using MediatR;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Mappers;

namespace WaAccount.Degiro.Queries;

public record GetDividendHistoryQuery(string UserId) : IRequest<IReadOnlyList<Dividend>>;

public class GetDividendHistoryQueryHandler(ITransactionRepository transactionRepository) : IRequestHandler<GetDividendHistoryQuery, IReadOnlyList<Dividend>>
{
	public async Task<IReadOnlyList<Dividend>> Handle(GetDividendHistoryQuery request, CancellationToken cancellationToken)
	{
		var transactions = await transactionRepository.GetDividendsAsync(request.UserId, cancellationToken);
		return transactions.Select(MapDividend).ToList();
	}

    private static Dividend MapDividend(Transaction transaction) => new()
    {
        ProductName = transaction.Product?.Name,
        ProductIsin = transaction.Product?.Isin,
        CurrencyCode = transaction.CurrencyCode,
        TransactionDate = transaction.TransactionDate,
        Amount = transaction.Amount,
        Description = transaction.Description,
        ExchangeRate = transaction.ExchangeRate.ToDetailsOrPlnFallback(transaction.CurrencyCode, transaction.TransactionDate)
    };
}
