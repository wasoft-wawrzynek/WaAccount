using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services.Import;

namespace WaAccount.Degiro.Services.TransactionProcessors;

public class BuyTransactionProcessor(IFinancialProductRepository productRepository, ITransactionRepository transactionRepository, IPurchaseLotRepository lotRepository, IPositionRepository positionRepository, IExchangeRateService exchangeRateService) : ITransactionProcessor
{
	public TransactionType TransactionType => TransactionType.Purchase;

	public async Task ProcessAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(row.Isin) || string.IsNullOrWhiteSpace(row.ProductName))
		{
			result.Warnings.Add($"Row {row.RowIndex}: Missing product info for buy transaction: {row.Description}");
			return;
		}

		var product = await productRepository.GetByIsinAsync(row.Isin, cancellationToken) ?? await productRepository.AddAsync(row.Isin, row.ProductName, cancellationToken);
		var rateReferenceDate = row.TransactionDateTime;
		var currencyCode = row.ChangeCurrency ?? "EUR";

		var tradeDetails = TradeDetailsParser.Parse(row.Description, currencyCode);

		if (tradeDetails == null)
		{
			result.Warnings.Add($"Row {row.RowIndex}: Could not parse buy details: {row.Description}");
			return;
		}

		var normalizedPricePerUnit = TradeDetailsParser.NormalizePricePerUnitForTransactionCurrency(
			tradeDetails.PricePerUnit,
			tradeDetails.PriceCurrencyCode,
			currencyCode);

		int? exchangeRateId = null;
		if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			var exchangeRate = await exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, rateReferenceDate, cancellationToken);
			if (exchangeRate == null)
			{
				result.Errors.Add($"Row {row.RowIndex}: Could not obtain exchange rate for {currencyCode} on {rateReferenceDate:yyyy-MM-dd}");
				return;
			}
			exchangeRateId = exchangeRate.Id;
		}

		var transaction = new Transaction
		{
			UserId = userId,
			Type = TransactionType.Purchase,
			ProductId = product.Id,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			Price = normalizedPricePerUnit,
			Quantity = tradeDetails.Quantity,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId,
			ImportKey = row.ImportKey,
			ExchangeRateId = exchangeRateId
		};

		transaction = await transactionRepository.AddAsync(transaction, cancellationToken);

		int? lotExchangeRateId = null;
		if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			var exchangeRate = await exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, rateReferenceDate, cancellationToken);
			if (exchangeRate == null)
			{
				result.Errors.Add($"Row {row.RowIndex}: Could not obtain exchange rate for {currencyCode} on {rateReferenceDate:yyyy-MM-dd}");
				return;
			}
			lotExchangeRateId = exchangeRate.Id;
		}

		var lot = new PurchaseLot
		{
			UserId = userId,
			ProductId = product.Id,
			TransactionId = transaction.Id,
			QuantityPurchased = tradeDetails.Quantity,
			QuantityRemaining = tradeDetails.Quantity,
			PricePerUnit = normalizedPricePerUnit,
			CurrencyCode = currencyCode,
			PurchaseDate = rateReferenceDate,
			ExchangeRateId = lotExchangeRateId
		};

		await lotRepository.AddAsync(lot, cancellationToken);

		await UpdatePositionAsync(userId, product.Id, tradeDetails.Quantity, normalizedPricePerUnit, currencyCode, cancellationToken);

		result.TransactionsImported++;
		result.PurchaseLotsCreated++;
	}

	private async Task UpdatePositionAsync(string userId, int productId, decimal quantityChange, decimal price, string currencyCode, CancellationToken cancellationToken)
	{
		var position = await positionRepository.GetByUserAndProductAsync(userId, productId, cancellationToken);

		if (position == null && quantityChange > 0)
		{
			position = new Position
			{
				UserId = userId,
				ProductId = productId,
				Quantity = quantityChange,
				AverageCostPrice = price,
				CurrencyCode = currencyCode
			};

			await positionRepository.AddAsync(position, cancellationToken);
		}
		else if (position != null)
		{
			if (quantityChange > 0)
			{
				var totalCost = (position.Quantity * position.AverageCostPrice) + (quantityChange * price);
				position.Quantity += quantityChange;
				position.AverageCostPrice = totalCost / position.Quantity;
			}
			else
			{
				position.Quantity += quantityChange;
			}

			position.UpdatedAt = DateTime.UtcNow;
			await positionRepository.UpdateAsync(position, cancellationToken);
		}
	}

}
