using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Mappers;

namespace WaAccount.Degiro.Services;

public interface ISalesService
{
	/// <summary>
	/// Returns detailed sale information for the specified user.
	/// </summary>
	Task<IReadOnlyList<SaleDetails>> GetSalesAsync(string userId, CancellationToken cancellationToken = default);
}

public class SalesService : ISalesService
{
	private readonly ILotAllocationRepository _lotAllocationRepository;

	public SalesService(ILotAllocationRepository lotAllocationRepository)
	{
		_lotAllocationRepository = lotAllocationRepository;
	}

	public async Task<IReadOnlyList<SaleDetails>> GetSalesAsync(string userId, CancellationToken cancellationToken = default)
	{
		var allocations = await _lotAllocationRepository.GetSalesAllocationsAsync(userId, cancellationToken);
		var sales = new List<SaleDetails>();

		foreach (var saleGroup in allocations.GroupBy(allocation => allocation.SaleTransactionId)
			.OrderBy(group => group.First().SaleTransaction.TransactionDate))
		{
			var transaction = saleGroup.First().SaleTransaction;
			var saleDetails = new SaleDetails
			{
				ProductName = transaction.Product?.Name,
				ProductIsin = transaction.Product?.Isin,
				CurrencyCode = transaction.CurrencyCode,
				TransactionDate = transaction.TransactionDate,
				Amount = transaction.Amount,
				Price = transaction.Price,
				Quantity = transaction.Quantity,
				ExchangeRate = transaction.ExchangeRate.ToDetails(),
				Allocations = saleGroup.Select(MapAllocation).ToList()
			};

			saleDetails.TotalResult = saleDetails.Allocations.Sum(allocation => allocation.TotalResult);
			saleDetails.TotalResultPln = saleDetails.Allocations.Sum(allocation => allocation.TotalResultPln);
			sales.Add(saleDetails);
		}

		return sales;
	}

	private static SaleAllocation MapAllocation(LotAllocation allocation)
	{
		var purchaseLot = allocation.PurchaseLot;
		var resultPerUnit = allocation.SalePrice - purchaseLot.PricePerUnit;
		var totalResult = resultPerUnit * allocation.QuantitySold;
		var saleRate = allocation.SaleExchangeRate?.Rate ?? 0m;
		var purchaseRate = allocation.PurchaseExchangeRate?.Rate ?? 0m;
		var resultPerUnitPln = (allocation.SalePrice * saleRate) - (purchaseLot.PricePerUnit * purchaseRate);
		var totalResultPln = resultPerUnitPln * allocation.QuantitySold;

		return new SaleAllocation
		{
			QuantitySold = allocation.QuantitySold,
			PurchasePricePerUnit = purchaseLot.PricePerUnit,
			PurchaseDate = purchaseLot.PurchaseDate,
			QuantityPurchased = purchaseLot.QuantityPurchased,
			PurchaseExchangeRate = purchaseLot.ExchangeRate.ToDetails(),
			ResultPerUnit = resultPerUnit,
			ResultPerUnitPln = resultPerUnitPln,
			TotalResult = totalResult,
			TotalResultPln = totalResultPln
		};
	}
}
