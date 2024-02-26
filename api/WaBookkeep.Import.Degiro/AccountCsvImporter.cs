using CsvHelper;
using System.Globalization;
using WaBookkeep.Database.Models;

namespace WaBookkeep.Import.Degiro;

/// <summary>
/// Loads data from "Account review" CSV export file
/// </summary>
public class AccountCsvImporter
{
    private readonly DegiroImportConfig _config = new();

    private List<Product> _products = new List<Product>();

    public bool Succeeded { get; private set; }
    public List<ITransaction> Transactions { get; private set; }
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
        foreach (var row in rows)
        {
            if (row.IsPurchase(_config))
            {
                ReadTrade(row, true);
                continue;
            }
            if (row.IsSale(_config))
            {
                ReadTrade(row, false);
                continue;
            }
            if (row.IsDividend(_config))
            {
                ReadDividend(row);
                continue;
            }
            if (row.IsFee(_config))
            {
                ReadFee(row);
                continue;
            }
        }
    }

    private void ReadTrade(AccountCsvRow row, bool isPurchase)
    {
        Transactions.Add(new Trade
        {
            Timestamp = row.BookingDate.Add(row.BookingTime),
            UnitPrice = row.GetTradeUnitPrice(new CultureInfo(_config.Culture)),
            TotalPrice = isPurchase ? -row.ChangeValue.Value : row.ChangeValue.Value,
            Currency = row.ChangeCurrency,
            Count = (isPurchase ? 1 : -1) * row.GetTradeCount(),
            Product = ReadProduct(row)
        });
    }

    private void ReadDividend(AccountCsvRow row)
    {
        Transactions.Add(new Dividend
        {
            Timestamp = row.BookingDate.Add(row.BookingTime),
            Amount = row.ChangeValue.Value,
            Currency = row.ChangeCurrency,
            Product = ReadProduct(row)
        });
    }

    private void ReadFee(AccountCsvRow row)
    {
        Transactions.Add(new Fee
        {
            Timestamp = row.BookingDate.Add(row.BookingTime),
            Amount = row.ChangeValue.Value,
            Currency = row.ChangeCurrency,
            Product = ReadProduct(row)
        });
    }

    private Product ReadProduct(AccountCsvRow row)
    {
        var product = _products.FirstOrDefault(p => p.Isin == row.Isin);
        if (product == null)
        {
            product = new Product { Name = row.Product, Isin = row.Isin };
            _products.Add(product);
        }
        return product;
    }
}
