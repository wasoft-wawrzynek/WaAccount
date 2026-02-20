using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;

namespace WaAccount.Degiro.Services;

public interface ISalesService
{
	/// <summary>
	/// Returns detailed sale information for the specified user.
	/// </summary>
	Task<IReadOnlyList<SaleDetailsResponse>> GetSalesAsync(string userId, CancellationToken cancellationToken = default);
}

public class SalesService : ISalesService
{
	private readonly ILotAllocationRepository _lotAllocationRepository;

	public SalesService(ILotAllocationRepository lotAllocationRepository)
	{
		_lotAllocationRepository = lotAllocationRepository;
	}

	public async Task<IReadOnlyList<SaleDetailsResponse>> GetSalesAsync(string userId, CancellationToken cancellationToken = default)
	{
		var allocations = await _lotAllocationRepository.GetSalesAllocationsAsync(userId, cancellationToken);
		var sales = new List<SaleDetailsResponse>();

		foreach (var saleGroup in allocations.GroupBy(allocation => allocation.SellTransactionId)
			.OrderBy(group => group.First().SellTransaction.TransactionDate))
		{
			var transaction = saleGroup.First().SellTransaction;
			var saleDetails = new SaleDetailsResponse
			{
				ProductName = transaction.Product?.Name,
				ProductIsin = transaction.Product?.Isin,
				CurrencyCode = transaction.CurrencyCode,
				TransactionDate = transaction.TransactionDate,
				Amount = transaction.Amount,
				Price = transaction.Price,
				Quantity = transaction.Quantity,
				ExchangeRate = MapExchangeRate(transaction.ExchangeRate),
				Allocations = saleGroup.Select(MapAllocation).ToList()
			};

			saleDetails.TotalGainLoss = saleDetails.Allocations.Sum(allocation => allocation.TotalGainLoss);
			sales.Add(saleDetails);
		}

		return sales;
	}

	private static SaleAllocation MapAllocation(LotAllocation allocation)
	{
		var purchaseLot = allocation.PurchaseLot;
		return new SaleAllocation
		{
			QuantitySold = allocation.QuantitySold,
			PurchasePricePerUnit = purchaseLot.PricePerUnit,
			PurchaseDate = purchaseLot.PurchaseDate,
			QuantityPurchased = purchaseLot.QuantityPurchased,
			PurchaseExchangeRate = MapExchangeRate(purchaseLot.ExchangeRate),
			GainLossPerUnit = allocation.GainLossPerUnit ?? 0m,
			TotalGainLoss = allocation.TotalGainLoss ?? 0m
		};
	}

	private static ExchangeRateDetails? MapExchangeRate(ExchangeRate? exchangeRate)
	{
		if (exchangeRate == null)
		{
			return null;
		}

		return new ExchangeRateDetails
		{
			CurrencyCode = exchangeRate.CurrencyCode,
			RateDate = exchangeRate.RateDate,
			PublishDate = exchangeRate.PublishDate,
			Rate = exchangeRate.Rate
		};
	}
}
