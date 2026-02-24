using MediatR;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Mappers;

namespace WaAccount.Degiro.Queries;

public record GetSalesQuery(string UserId) : IRequest<IReadOnlyList<SaleDetails>>;

public class GetSalesQueryHandler(ILotAllocationRepository lotAllocationRepository) : IRequestHandler<GetSalesQuery, IReadOnlyList<SaleDetails>>
{
	public async Task<IReadOnlyList<SaleDetails>> Handle(GetSalesQuery request, CancellationToken cancellationToken)
	{
		var allocations = await lotAllocationRepository.GetSalesAllocationsAsync(request.UserId, cancellationToken);
		var sales = new List<SaleDetails>();

		foreach (var saleGroup in allocations.GroupBy(allocation => allocation.SaleTransactionId).OrderBy(group => group.First().SaleTransaction.TransactionDate))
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
