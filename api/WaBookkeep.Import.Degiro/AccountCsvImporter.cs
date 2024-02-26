using CsvHelper;
using System.Globalization;
using WaBookkeep.Database.Models;

namespace WaBookkeep.Import.Degiro;

/// <summary>
/// Loads data from "Account review" CSV export file
/// </summary>
public class AccountCsvImporter
{
    private const string PurchasePrefix = "Kupno";
    private const string SalePrefix = "Sprzedaż";
    private static readonly CultureInfo Culture = CultureInfo.CreateSpecificCulture("pl-pl");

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
            if (row.IsPurchase(PurchasePrefix))
            {
                ReadTrade(row, true);
                continue;
            }
            if (row.IsSale(SalePrefix))
            {
                ReadTrade(row, false);
                continue;
            }
        }
    }

    private void ReadTrade(AccountCsvRow row, bool isPurchase)
    {
        Transactions.Add(new Trade
        {
            Timestamp = row.BookingDate.Add(row.BookingTime),
            UnitPrice = row.GetTradeUnitPrice(Culture),
            TotalPrice = isPurchase ? -row.ChangeValue.Value : row.ChangeValue.Value,
            Currency = row.ChangeCurrency,
            Count = row.GetTradeCount(),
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
