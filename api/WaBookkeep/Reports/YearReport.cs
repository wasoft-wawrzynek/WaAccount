using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;
using System.Globalization;
using WaBookkeep.Database.Models;

namespace WaBookkeep.Reports;

public class YearReport
{
    private readonly IEnumerable<DividendReportRow> _dividends;
    private readonly IEnumerable<FeeReportRow> _fees;
    private readonly IEnumerable<SaleReportRow> _sales;

    public YearReport(IEnumerable<Dividend> dividends, IEnumerable<Fee> fees, IEnumerable<Sale> sales)
    {
        _dividends = dividends.Select(d => new DividendReportRow(d));
        _fees = fees.Select(f => new FeeReportRow(f));
        _sales = SaleReportRow.CreateRows(sales);
    }

    public byte[] GenerateXls()
    {
        using (var stream = new MemoryStream())
        {
            using (var writer = new StreamWriter(stream))
            {
                IWorkbook workbook = new XSSFWorkbook();

                AddDividendsSheet(workbook);
                AddFeesSheet(workbook);
                AddSalesSheet(workbook);

                workbook.Write(stream);
            }

            return stream.ToArray();
        }
    }

    private void AddDividendsSheet(IWorkbook workbook)
    {
        var sheet = workbook.CreateSheet("Dywidendy");
        sheet.Title("Dywidendy", 6);

        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 0, 0));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 1, 2));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 3, 4));
        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 5, 5));
        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 6, 6));

        var headerRow = sheet.CreateRow(1);
        headerRow.AddCell(0).Header().Text("Data");
        headerRow.AddCell(1).Header().Text("Produkt");
        headerRow.AddCell(3).Header().Text("Przychód");
        headerRow.AddCell(5).Header().Text("Data kursu NBP");
        headerRow.AddCell(6).Header().Text("Wartość [PLN]");

        var subHeaderRow = sheet.CreateRow(2);
        subHeaderRow.AddCell(1).Header().Text("Nazwa");
        subHeaderRow.AddCell(2).Header().Text("ISIN");
        subHeaderRow.AddCell(3).Header().Text("Kwoa");
        subHeaderRow.AddCell(4).Header().Text("Waluta");

        var rowIndex = 3;
        foreach (var item in _dividends)
        {
            var row = sheet.CreateRow(rowIndex++);
            row.AddCell(0).Date(item.payDate);
            row.AddCell(1).Text(item.productName);
            row.AddCell(2).Text(item.productIsin);
            row.AddCell(3).Currency(item.amount);
            row.AddCell(4).Text(item.currency);
            row.AddCell(5).Date(item.exchangeDate);
            row.AddCell(6).Currency(item.value);
        }

        var sumRow = sheet.CreateRow(rowIndex);
        sumRow.AddCell(5).Header().Text("Suma");
        sumRow.AddCell(6).Header().Currency().Formula($"SUM(G3:G{rowIndex})");

        sheet.Autosize([0, 1, 2, 5]);
    }

    private void AddFeesSheet(IWorkbook workbook)
    {
        var sheet = workbook.CreateSheet("Opłaty transakcyjne");
        sheet.Title("Opłaty transakcyjne", 5);

        var headerRow = sheet.CreateRow(1);
        headerRow.AddCell(0).Header().Text("Data");
        headerRow.AddCell(1).Header().Text("Opis");
        headerRow.AddCell(2).Header().Text("Kwota");
        headerRow.AddCell(3).Header().Text("Waluta");
        headerRow.AddCell(4).Header().Text("Data kursu NBP");
        headerRow.AddCell(5).Header().Text("Wartość [PLN]");

        var rowIndex = 2;
        foreach (var item in _fees)
        {
            var row = sheet.CreateRow(rowIndex++);
            row.AddCell(0).Date(item.payDate);
            row.AddCell(1).Text(item.description);
            row.AddCell(2).Currency(item.amount);
            row.AddCell(3).Text(item.currency);
            row.AddCell(4).Date(item.exchangeDate);
            row.AddCell(5).Currency(item.value);
        }

        var sumRow = sheet.CreateRow(rowIndex);
        sumRow.AddCell(4).Header().Text("Suma");
        sumRow.AddCell(5).Header().Formula($"SUM(F3:F{rowIndex})");

        sheet.Autosize([0, 1, 4]);
    }

    private void AddSalesSheet(IWorkbook workbook)
    {
        var sheet = workbook.CreateSheet("Sprzedaż");
        sheet.Title("Sprzedaż", 15);

        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 0, 2));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 3, 8));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 9, 14));
        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 15, 15));

        var headerRow = sheet.CreateRow(1);
        headerRow.AddCell(0).Header().Text("Dane produktu");
        headerRow.AddCell(3).Header().Text("Dane zakupu");
        headerRow.AddCell(9).Header().Text("Dane sprzedaży");
        headerRow.AddCell(15).Header().Text("Zmiana");

        var subHeaderRow = sheet.CreateRow(2);
        subHeaderRow.AddCell(0).Header().Text("Nazwa");
        subHeaderRow.AddCell(1).Header().Text("ISIN");
        subHeaderRow.AddCell(2).Header().Text("Ilość");
        subHeaderRow.AddCell(3).Header().Text("Data");
        subHeaderRow.AddCell(4).Header().Text("Cena jedn.");
        subHeaderRow.AddCell(5).Header().Text("Waluta");
        subHeaderRow.AddCell(6).Header().Text("Wartość jedn. [PLN]");
        subHeaderRow.AddCell(7).Header().Text("Data kursu NBP");
        subHeaderRow.AddCell(8).Header().Text("Wartość [PLN]");
        subHeaderRow.AddCell(9).Header().Text("Data");
        subHeaderRow.AddCell(10).Header().Text("Cena jedn.");
        subHeaderRow.AddCell(11).Header().Text("Waluta");
        subHeaderRow.AddCell(12).Header().Text("Wartość jedn. [PLN]");
        subHeaderRow.AddCell(13).Header().Text("Data kursu NBP");
        subHeaderRow.AddCell(14).Header().Text("Wartość [PLN]");

        var rowIndex = 3;
        foreach (var item in _sales)
        {
            var row = sheet.CreateRow(rowIndex++);
            row.AddCell(0).Text(item.ProductName);
            row.AddCell(1).Text(item.ProductIsin);
            row.AddCell(2).Integer(item.Quantity);
            row.AddCell(3).DateTime(item.PurchaseDate);
            row.AddCell(4).Currency(item.PurchaseUnitPrice);
            row.AddCell(5).Text(item.PurchaseCurrency);
            row.AddCell(6).Currency(item.PurchaseUnitvalue);
            row.AddCell(7).Date(item.PurchaseExchangeDate);
            row.AddCell(8).Currency(item.PurchaseTotalValue);
            row.AddCell(9).DateTime(item.SaleDate);
            row.AddCell(10).Currency(item.SaleUnitPrice);
            row.AddCell(11).Text(item.SaleCurrency);
            row.AddCell(12).Currency(item.SaleUnitvalue);
            row.AddCell(13).Date(item.SaleExchangeDate);
            row.AddCell(14).Currency(item.SaleTotalValue);
            row.AddCell(15).Currency(item.Difference);
        }

        var sumRow = sheet.CreateRow(rowIndex);
        sumRow.AddCell(14).Header().Text("Suma");
        sumRow.AddCell(15).Header().Formula($"SUM(P4:P{rowIndex})");

        sheet.Autosize([0,1,2,3,7,9,13]);
    }
}
