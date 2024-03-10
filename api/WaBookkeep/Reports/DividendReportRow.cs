using WaBookkeep.Database.Models;

namespace WaBookkeep.Reports;

internal record DividendReportRow(DateOnly payDate, string productName, string productIsin, decimal amount, string currency, DateOnly exchangeDate, decimal value)
{
    public DividendReportRow(Dividend dividend) : this(
        payDate: DateOnly.FromDateTime(dividend.Timestamp),
        productName: dividend.Product.Name,
        productIsin: dividend.Product.Isin,
        amount: dividend.Amount,
        currency: dividend.Currency,
        exchangeDate: DateOnly.FromDateTime(dividend.ValueDate),
        value: dividend.Value
    )
    { }
}
