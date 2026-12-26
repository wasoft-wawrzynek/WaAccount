using MediatR;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Mappers;

namespace WaAccount.Degiro.Queries;

public record GetFeeHistoryQuery(string UserId) : IRequest<IReadOnlyList<Fee>>;

public class GetFeeHistoryQueryHandler(ITransactionRepository transactionRepository) : IRequestHandler<GetFeeHistoryQuery, IReadOnlyList<Fee>>
{
	public async Task<IReadOnlyList<Fee>> Handle(GetFeeHistoryQuery request, CancellationToken cancellationToken)
	{
		var transactions = await transactionRepository.GetFeesAsync(request.UserId, cancellationToken);
		return transactions.Select(MapFee).ToList();
	}

    private static Fee MapFee(Transaction transaction) => new()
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
