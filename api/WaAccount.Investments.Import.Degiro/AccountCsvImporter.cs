using CsvHelper;
using System.Globalization;
using WaAccount.Investments.Import.Degiro.Models;
using WaAccount.Investments.Models;

namespace WaAccount.Investments.Import.Degiro;

/// <summary>
/// Loads data from "Account review" CSV export file
/// </summary>
public class AccountCsvImporter
{
    private readonly DegiroImportConfig _config = new();

    public bool Succeeded { get; private set; }
    public List<ITransaction> Transactions { get; private set; }
    public List<string> IgnoredRows { get; private set; }
    public string? Error { get; private set; }

    public async Task Execute(string csvFilePath)
    {
        try
        {
            var rows = await GetRows(csvFilePath);
            AnalyseRows(rows);
            Succeeded = true;
        }
        catch (Exception ex)
        {
            Succeeded = false;
            Error = ex.Message;
        }
    }

    private static async Task<IEnumerable<AccountCsvRow>> GetRows(string csvFilePath)
    {
        using (var reader = new StreamReader(csvFilePath))
        using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
        {
            return await csv.GetRecordsAsync<AccountCsvRow>().ToListAsync();
        }
    }

    private void AnalyseRows(IEnumerable<AccountCsvRow> rows)
    {
        Transactions = new List<ITransaction>();
        IgnoredRows = new List<string>();

        foreach (var row in rows)
        {
            if (ReadDividend(row, _config, out var dividend))
            { 
                Transactions.Add(dividend);
                continue;
            }
            if (ReadFee(row, _config, out var fee))
            {
                Transactions.Add(fee);
                continue;
            }
            if (ReadTrade(row, out var trade))
            {
                Transactions.Add(trade);
                continue;
            }
            IgnoredRows.Add(row.Description);
        }
    }

    private bool ReadTrade(AccountCsvRow row, out Trade trade)
    {
        if (!TradeRow.TryParse(row.Description, _config, out var tradeRow))
        {
            trade = null;
            return false;
        }

        trade = new Trade
        {
            Comment = tradeRow.Comment,
            Timestamp = row.BookingDate.Add(row.BookingTime),
            UnitPrice = tradeRow.UnitPrice,
            TotalPrice = tradeRow.Action == TradeAction.Sale ? row.ChangeValue.Value : -row.ChangeValue.Value,
            Currency = tradeRow.Currency,
            Quantity = tradeRow.Action == TradeAction.Sale ? -tradeRow.Quantity : tradeRow.Quantity,
            ProductName = row.Product,
            ProductIsin = row.Isin
        };

        return true;
    }

    private bool ReadDividend(AccountCsvRow row, DegiroImportConfig config, out Dividend dividend)
    {
        if (!row.Description.StartsWith(config.DividendPrefix))
        {
            dividend = null;
            return false;
        }

        dividend = new Dividend
        {
            Timestamp = row.BookingDate.Add(row.BookingTime),
            Amount = row.ChangeValue.Value,
            Currency = row.ChangeCurrency,
            ProductName = row.Product,
            ProductIsin = row.Isin
        };
        return true;
    }

    private bool ReadFee(AccountCsvRow row, DegiroImportConfig config, out Fee fee)
    {
        if (!row.Description.StartsWith(config.FeePrefix) || 
            (!row.Description.Contains("Op³ata") && !row.Description.Contains("Fee")))
        {
            fee = null;
            return false;
        }

        fee = new Fee
        {
            Timestamp = row.BookingDate.Add(row.BookingTime),
            Description = row.Description,
            Amount = -row.ChangeValue.Value,
            Currency = row.ChangeCurrency,
            ProductName = row.Product,
            ProductIsin = row.Isin
        };
        return true;
    }
}
