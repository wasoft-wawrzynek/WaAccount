using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Reports;

internal class SaleReportRow(string productName, string productIsin, int quantity, string currency,
    DateTime purchaseDate, decimal purchaseUnitPrice, decimal purchaseUnitvalue, DateOnly purchaseExchangeDate, decimal purchaseExchangeRate,
    DateTime saleDate, decimal saleUnitPrice, decimal saleUnitvalue, DateOnly saleExchangeDate, decimal saleExchangeRate)
{
    public string ProductName { get; } = productName;
    public string ProductIsin { get; } = productIsin;
    public int Quantity { get; } = quantity;

    public DateTime PurchaseDate { get; } = purchaseDate;
    public decimal PurchaseUnitPrice { get; } = purchaseUnitPrice;
    public string PurchaseCurrency { get; } = currency;
    public decimal PurchaseUnitvalue { get; } = purchaseUnitvalue;
    public DateOnly PurchaseExchangeDate { get; } = purchaseExchangeDate;
    public decimal PurchaseExchangeRate { get; } = purchaseExchangeRate;
    public decimal PurchaseTotalValue => Quantity * PurchaseUnitvalue;

    public DateTime SaleDate { get; } = saleDate;
    public decimal SaleUnitPrice { get; } = saleUnitPrice;
    public string SaleCurrency { get; } = currency;
    public decimal SaleUnitvalue { get; } = saleUnitvalue;
    public DateOnly SaleExchangeDate { get; } = saleExchangeDate;
    public decimal SaleExchangeRate { get; } = saleExchangeRate;
    public decimal SaleTotalValue => Quantity * SaleUnitvalue;

    public decimal Difference => SaleTotalValue - PurchaseTotalValue;

    public static IEnumerable<SaleReportRow> CreateRows(IEnumerable<Sale> sales)
    {
        foreach (var sale in sales)
        {
            foreach (var item in sale.SaleItems)
            {
                yield return new SaleReportRow(
                    productName: sale.Product.Name,
                    productIsin: sale.Product.Isin,
                    quantity: item.Quantity,
                    currency: sale.Currency,
                    saleDate: sale.Timestamp,
                    saleUnitPrice: sale.UnitPrice,
                    saleUnitvalue: sale.UnitValue,
                    saleExchangeDate: sale.ValueDate,
                    saleExchangeRate: sale.ExchangeRate,
                    purchaseDate: item.Holding.Timestamp,
                    purchaseUnitPrice: item.Holding.UnitPrice,
                    purchaseUnitvalue: item.Holding.UnitValue,
                    purchaseExchangeDate: item.Holding.ValueDate,
                    purchaseExchangeRate: item.Holding.ExchangeRate);
            }
        }
    }
}
