using System.Globalization;
using System.Text;

namespace WaAccount.Degiro.Tests.TestSupport;

internal sealed class CsvImportBuilder
{
    private readonly List<string> _rows = [];

    public CsvImportBuilder AddRow(
        DateTime transactionDateTime,
        DateTime executionDate,
        string? productName,
        string? isin,
        string description,
        decimal? exchangeRate,
        string? changeCurrency,
        decimal? changeAmount,
        string? balanceCurrency,
        decimal? balanceAmount,
        string? orderId)
    {
        var values = new[]
        {
            transactionDateTime.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture),
            transactionDateTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            executionDate.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture),
            productName ?? string.Empty,
            isin ?? string.Empty,
            description,
            FormatDecimal(exchangeRate),
            changeCurrency ?? string.Empty,
            FormatDecimal(changeAmount),
            balanceCurrency ?? string.Empty,
            FormatDecimal(balanceAmount),
            orderId ?? string.Empty
        };

        _rows.Add(string.Join(",", values.Select(Escape)));
        return this;
    }

    public Stream BuildStream()
    {
        var header = "Date,Time,ValueDate,Product,ISIN,Description,ExchangeRate,ChangeCurrency,ChangeAmount,BalanceCurrency,BalanceAmount,OrderId";
        var csv = new StringBuilder();
        csv.AppendLine(header);

        foreach (var row in _rows)
        {
            csv.AppendLine(row);
        }

        return new MemoryStream(Encoding.UTF8.GetBytes(csv.ToString()));
    }

    public int RowCount => _rows.Count;

    private static string FormatDecimal(decimal? value)
    {
        return value?.ToString("0.############################", CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static string Escape(string value)
    {
        if (!value.Contains(',') && !value.Contains('"'))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
