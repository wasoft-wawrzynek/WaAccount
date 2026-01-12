using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Reports;

internal record FeeReportRow(DateOnly payDate, string description, decimal amount, string currency, DateOnly exchangeDate, decimal exchangeRate, decimal value)
{
    public FeeReportRow(Fee fee) : this(
        payDate: DateOnly.FromDateTime(fee.Timestamp),
        description: fee.Description,
        amount: fee.Amount,
        currency: fee.Currency,
        exchangeDate: fee.ValueDate,
        exchangeRate: fee.ExchangeRate,
        value: fee.Value)
    { }
}
