using CsvHelper;
using System.Globalization;
using WaBookkeep.Database.Models;
using WaBookkeep.Database.Repositories;
using WaBookkeep.Reports;

namespace WaBookkeep.Services;

public class ReportsService : IReportsService
{
    private readonly ITransactionRepository _repository;

    public ReportsService(ITransactionRepository repository)
    {
        _repository = repository;
    }

    public async Task<byte[]> GenerateDividendCsv(DateOnly startDate, DateOnly endDate)
    {
        var dividends = await _repository.GetDividends(startDate.ToDateTime(new TimeOnly(0, 0)), endDate.ToDateTime(new TimeOnly(23, 59, 59)));
        var rows = dividends.Select(d => new DividendReportRow(d));
        return await GenerateCsvAsync(rows);
    }

    public async Task<byte[]> GenerateFeeCsv(DateOnly startDate, DateOnly endDate)
    {
        var fees = await _repository.GetFees(startDate.ToDateTime(new TimeOnly(0, 0)), endDate.ToDateTime(new TimeOnly(23, 59, 59)));
        var rows = fees.Select(d => new FeeReportRow(d));
        return await GenerateCsvAsync(rows);
    }

    public async Task<byte[]> GenerateSaleCsv(DateOnly startDate, DateOnly endDate)
    {
        var sales = await _repository.GetSales(startDate.ToDateTime(new TimeOnly(0, 0)), endDate.ToDateTime(new TimeOnly(23, 59, 59)));
        var rows = SaleReportRow.CreateRows(sales);
        return await GenerateCsvAsync(rows);
    }

    private async Task<byte[]> GenerateCsvAsync<T>(IEnumerable<T> rows, string cultureName = "pl-pl")
    {
        var culture = string.IsNullOrEmpty(cultureName) ? CultureInfo.InvariantCulture : new CultureInfo(cultureName);

        using (var stream = new MemoryStream())
        {
            using (var writer = new StreamWriter(stream))
            using (var csv = new CsvWriter(writer, culture))
            {
                await csv.WriteRecordsAsync(rows);
            }
            return stream.ToArray();
        }
    }
}