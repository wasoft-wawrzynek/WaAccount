using System.Globalization;
using System.Text.RegularExpressions;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services.Import;

namespace WaAccount.Degiro.Services.TransactionProcessors;

public class SaleTransactionProcessor(
	IFinancialProductRepository productRepository, ITransactionRepository transactionRepository, 
	IPurchaseLotRepository lotRepository, ILotAllocationRepository allocationRepository, 
	IPositionRepository positionRepository, IExchangeRateService exchangeRateService) : ITransactionProcessor
{
	public TransactionType TransactionType => TransactionType.Sale;

	public async Task ProcessAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(row.Isin) || string.IsNullOrWhiteSpace(row.ProductName))
		{
			result.Warnings.Add($"Row {row.RowIndex}: Missing product info for sell transaction: {row.Description}");
			return;
		}

		var product = await productRepository.GetByIsinAsync(row.Isin, cancellationToken);
		var rateReferenceDate = row.TransactionDateTime;
		if (product == null)
		{
			result.Errors.Add($"Row {row.RowIndex}: Product not found for sell transaction: {row.Isin}");
			return;
		}

		var (quantity, pricePerUnit) = ParseBuySellDetails(row.Description);

		if (!quantity.HasValue || !pricePerUnit.HasValue)
		{
			result.Warnings.Add($"Row {row.RowIndex}: Could not parse sell details: {row.Description}");
			return;
		}

		var currencyCode = row.ChangeCurrency ?? "EUR";

		int? saleExchangeRateId = null;
		if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			var saleExchangeRate = await exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, rateReferenceDate, cancellationToken);
			if (saleExchangeRate == null)
			{
				result.Errors.Add($"Row {row.RowIndex}: Could not obtain exchange rate for {currencyCode} on {rateReferenceDate:yyyy-MM-dd}");
				return;
			}
			saleExchangeRateId = saleExchangeRate.Id;
		}

		var transaction = new Transaction
		{
			UserId = userId,
			Type = TransactionType.Sale,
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
			ExchangeRateId = saleExchangeRateId
		};

		transaction = await transactionRepository.AddAsync(transaction, cancellationToken);

		await AllocateFromLotsAsync(userId, product.Id, transaction.Id, quantity.Value, pricePerUnit.Value, currencyCode, rateReferenceDate, result, cancellationToken);

		await UpdatePositionAsync(userId, product.Id, -quantity.Value, pricePerUnit.Value, currencyCode, cancellationToken);

		result.TransactionsImported++;
	}

	private async Task AllocateFromLotsAsync(string userId, int productId, int saleTransactionId, decimal quantityToSell, decimal salePrice, string currencyCode, DateTime saleDate, ImportResult result, CancellationToken cancellationToken)
	{
		var availableLots = await lotRepository.GetAvailableLotsAsync(userId, productId, cancellationToken);
		var remainingToAllocate = quantityToSell;

		foreach (var lot in availableLots)
		{
			if (remainingToAllocate <= 0)
				break;

			var quantityFromThisLot = Math.Min(remainingToAllocate, lot.QuantityRemaining);

			int? purchaseExchangeRateId = null;
			if (!string.Equals(lot.CurrencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
			{
				var purchaseExchangeRate = await exchangeRateService.GetTransactionExchangeRateAsync(lot.CurrencyCode, lot.PurchaseDate, cancellationToken);
				if (purchaseExchangeRate == null)
				{
					result.Errors.Add($"Lot from row {lot.Id}: Could not obtain exchange rate for {lot.CurrencyCode} on {lot.PurchaseDate:yyyy-MM-dd}");
					continue;
				}
				purchaseExchangeRateId = purchaseExchangeRate.Id;
			}

			int? saleExchangeRateId = null;
			if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
			{
				var saleExchangeRate = await exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, saleDate, cancellationToken);
				if (saleExchangeRate == null)
				{
					result.Errors.Add($"Could not obtain exchange rate for {currencyCode} on {saleDate:yyyy-MM-dd}");
					continue;
				}
				saleExchangeRateId = saleExchangeRate.Id;
			}

			var allocation = new LotAllocation
			{
				SaleTransactionId = saleTransactionId,
				PurchaseLotId = lot.Id,
				QuantitySold = quantityFromThisLot,
				SalePrice = salePrice,
				CurrencyCode = currencyCode,
				SaleDate = saleDate,
				SaleExchangeRateId = saleExchangeRateId,
				PurchaseExchangeRateId = purchaseExchangeRateId
			};

			await allocationRepository.AddAsync(allocation, cancellationToken);

			lot.QuantityRemaining -= quantityFromThisLot;
			await lotRepository.UpdateAsync(lot, cancellationToken);

			remainingToAllocate -= quantityFromThisLot;
			result.LotAllocationsCreated++;
		}

		if (remainingToAllocate > 0)
		{
			result.Warnings.Add($"Could not fully allocate sale: {remainingToAllocate} units remaining for product {productId}");
		}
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
