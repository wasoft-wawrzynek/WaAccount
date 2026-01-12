using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Reports;

internal record DividendReportRow(DateOnly payDate, string productName, string productIsin, decimal amount, string currency, DateOnly exchangeDate, decimal exchangeRate, decimal value)
{
    public DividendReportRow(Dividend dividend) : this(
        payDate: DateOnly.FromDateTime(dividend.Timestamp),
        productName: dividend.Product.Name,
        productIsin: dividend.Product.Isin,
        amount: dividend.Amount,
        currency: dividend.Currency,
        exchangeDate: dividend.ValueDate,
        exchangeRate: dividend.ExchangeRate,
        value: dividend.Value
    )
    { }
}
