namespace WaBookkeep.Reports;

internal class SaleReportRow(string productName, string productIsin, int quantity,
    DateTime purchaseDate, decimal purchaseUnitPrice, decimal purchaseUnitvalue, DateOnly purchaseExchangeDate,
    DateTime saleDate, decimal saleUnitPrice, string currency, decimal saleUnitvalue, DateOnly saleExchangeDate)
{
    public string ProductName { get; } = productName;
    public string ProductIsin { get; } = productIsin;
    public int Quantity { get; } = quantity;
    public DateTime PurchaseDate { get; } = purchaseDate;
    public decimal PurchaseUnitPrice { get; } = purchaseUnitPrice;
    public string PurchaseCurrency { get; } = currency;
    public decimal PurchaseUnitvalue { get; } = purchaseUnitvalue;
    public DateOnly PurchaseExchangeDate { get; } = purchaseExchangeDate;
    public decimal PurchaseTotalValue => Quantity * PurchaseUnitvalue;
    public DateTime SaleDate { get; } = saleDate;
    public decimal SaleUnitPrice { get; } = saleUnitPrice;
    public string SaleCurrency { get; } = currency;
    public decimal SaleUnitvalue { get; } = saleUnitvalue;
    public DateOnly SaleExchangeDate { get; } = saleExchangeDate;
    public decimal SaleTotalValue => Quantity * SaleUnitvalue;
    public decimal Difference => SaleTotalValue - PurchaseTotalValue;
}
