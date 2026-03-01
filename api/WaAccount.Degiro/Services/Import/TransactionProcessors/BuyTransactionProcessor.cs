using System.Globalization;
using System.Text.RegularExpressions;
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

		var (quantity, pricePerUnit) = ParseBuySellDetails(row.Description);

		if (!quantity.HasValue || !pricePerUnit.HasValue)
		{
			result.Warnings.Add($"Row {row.RowIndex}: Could not parse buy details: {row.Description}");
			return;
		}

		var currencyCode = row.ChangeCurrency ?? "EUR";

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
			Price = pricePerUnit.Value,
			Quantity = quantity.Value,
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
			QuantityPurchased = quantity.Value,
			QuantityRemaining = quantity.Value,
			PricePerUnit = pricePerUnit.Value,
			CurrencyCode = currencyCode,
			PurchaseDate = rateReferenceDate,
			ExchangeRateId = lotExchangeRateId
		};

		await lotRepository.AddAsync(lot, cancellationToken);

		await UpdatePositionAsync(userId, product.Id, quantity.Value, pricePerUnit.Value, currencyCode, cancellationToken);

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

	private static (decimal? quantity, decimal? pricePerUnit) ParseBuySellDetails(string description)
	{
		var match = Regex.Match(description, @"(\d+)\s+.*?@([\d,\.]+)", RegexOptions.IgnoreCase);

		if (match.Success)
		{
			var quantityStr = match.Groups[1].Value;
			var priceStr = match.Groups[2].Value.Replace(",", ".");

			if (decimal.TryParse(quantityStr, out var quantity) &&
				decimal.TryParse(priceStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
			{
				return (quantity, price);
			}
		}

		return (null, null);
	}
}
