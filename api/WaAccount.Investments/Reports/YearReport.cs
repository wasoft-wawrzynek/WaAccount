using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;
using System.Globalization;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Reports;

public class YearReport
{
    private readonly IEnumerable<DividendReportRow> _dividends;
    private readonly IEnumerable<FeeReportRow> _fees;
    private readonly IEnumerable<SaleReportRow> _saleRows;
    private readonly IEnumerable<Sale> _sales;

    public YearReport(IEnumerable<Dividend> dividends, IEnumerable<Fee> fees, IEnumerable<Sale> sales)
    {
        _dividends = dividends.Select(d => new DividendReportRow(d));
        _fees = fees.Select(f => new FeeReportRow(f));
        _sales = sales;
        _saleRows = SaleReportRow.CreateRows(sales);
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
        var sheet = workbook.AddSheet("Dywidendy", 7);

        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 0, 0));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 1, 2));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 3, 4));
        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 5, 6));
        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 7, 7));

        var headerRow = sheet.CreateRow(1);
        headerRow.AddCell(0).Header().Text("Data");
        headerRow.AddCell(1).Header().Text("Produkt");
        headerRow.AddCell(3).Header().Text("Przychód");
        headerRow.AddCell(5).Header().Text("Kursu NBP");
        headerRow.AddCell(7).Header().Text("Wartoœæ [PLN]");

        var subHeaderRow = sheet.CreateRow(2);
        subHeaderRow.AddCell(1).Header().Text("Nazwa");
        subHeaderRow.AddCell(2).Header().Text("ISIN");
        subHeaderRow.AddCell(3).Header().Text("Kwota");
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
            row.AddCell(5).Currency(item.exchangeRate);
            row.AddCell(6).Date(item.exchangeDate);
            row.AddCell(7).Currency(item.value);
        }

        var sumRow = sheet.CreateRow(rowIndex);
        sumRow.AddCell(6).Header().Text("Suma");
        sumRow.AddCell(7).Header().Currency().Formula($"SUM(H3:H{rowIndex})");

        sheet.Autosize([0, 1, 2, 6]);
    }

    private void AddFeesSheet(IWorkbook workbook)
    {
        var sheet = workbook.AddSheet("Op³aty transakcyjne", 6);

        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 4, 5));

        var headerRow = sheet.CreateRow(1);
        headerRow.AddCell(0).Header().Text("Data");
        headerRow.AddCell(1).Header().Text("Opis");
        headerRow.AddCell(2).Header().Text("Kwota");
        headerRow.AddCell(3).Header().Text("Waluta");
        headerRow.AddCell(4).Header().Text("Kursu NBP");
        headerRow.AddCell(6).Header().Text("Wartoœæ [PLN]");

        var rowIndex = 2;
        foreach (var item in _fees)
        {
            var row = sheet.CreateRow(rowIndex++);
            row.AddCell(0).Date(item.payDate);
            row.AddCell(1).Text(item.description);
            row.AddCell(2).Currency(item.amount);
            row.AddCell(3).Text(item.currency);
            row.AddCell(4).Currency(item.exchangeRate);
            row.AddCell(5).Date(item.exchangeDate);
            row.AddCell(6).Currency(item.value);
        }

        var sumRow = sheet.CreateRow(rowIndex);
        sumRow.AddCell(5).Header().Text("Suma");
        sumRow.AddCell(6).Header().Formula($"SUM(G3:G{rowIndex})");

        sheet.Autosize([0, 1, 5]);
    }

    private void AddSalesSheet(IWorkbook workbook)
    {
        var sheet = workbook.AddSheet("Sprzeda¿", 19);

        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 0, 0));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 1, 2));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 3, 10));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 11, 18));
        sheet.AddMergedRegion(new CellRangeAddress(2, 2, 8, 9));
        sheet.AddMergedRegion(new CellRangeAddress(2, 2, 16, 17));
        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 19, 19));

        var headerRow = sheet.CreateRow(1);
        headerRow.AddCell(0).Header().Text("#");
        headerRow.AddCell(1).Header().Text("Dane produktu");
        headerRow.AddCell(3).Header().Text("Dane zakupu");
        headerRow.AddCell(11).Header().Text("Dane sprzeda¿y");
        headerRow.AddCell(19).Header().Text("Zmiana");

        var subHeaderRow = sheet.CreateRow(2);
        subHeaderRow.AddCell(1).Header().Text("Nazwa");
        subHeaderRow.AddCell(2).Header().Text("ISIN");
        subHeaderRow.AddCell(3).Header().Text("Data");
        subHeaderRow.AddCell(4).Header().Text("Iloœæ");
        subHeaderRow.AddCell(5).Header().Text("Cena jedn.");
        subHeaderRow.AddCell(6).Header().Text("Waluta");
        subHeaderRow.AddCell(7).Header().Text("Wartoœæ jedn. [PLN]");
        subHeaderRow.AddCell(8).Header().Text("Kurs NBP");
        subHeaderRow.AddCell(10).Header().Text("Wartoœæ [PLN]");
        subHeaderRow.AddCell(11).Header().Text("Data");
        subHeaderRow.AddCell(12).Header().Text("Iloœæ");
        subHeaderRow.AddCell(13).Header().Text("Cena jedn.");
        subHeaderRow.AddCell(14).Header().Text("Waluta");
        subHeaderRow.AddCell(15).Header().Text("Wartoœæ jedn. [PLN]");
        subHeaderRow.AddCell(16).Header().Text("Kursu NBP");
        subHeaderRow.AddCell(18).Header().Text("Wartoœæ [PLN]");

        var saleIndex = 1;
        var rowIndex = 3;
        foreach (var sale in _sales)
        {
            var column = 0;
            var mergedRows = sale.SaleItems.Count();
            var firstRow = sheet.CreateRow(rowIndex++);
            firstRow.AddCell(column++).MergeBelow(mergedRows).Text(saleIndex++.ToString());
            firstRow.AddCell(column++).MergeBelow(mergedRows).Text(sale.Product.Name);
            firstRow.AddCell(column++).MergeBelow(mergedRows).Text(sale.Product.Isin);

            foreach (var purchase in sale.SaleItems)
            {
                column = 3;
                var row = purchase == sale.SaleItems.First() 
                    ? firstRow
                    : sheet.CreateRow(rowIndex++);
                row.AddCell(column++).DateTime(purchase.Holding.Timestamp);
                row.AddCell(column++).Integer(purchase.Quantity);
                row.AddCell(column++).Currency(purchase.Holding.UnitPrice);
                row.AddCell(column++).Text(purchase.Holding.Currency);
                row.AddCell(column++).Currency(purchase.Holding.UnitValue);
                row.AddCell(column++).Currency(purchase.Holding.ExchangeRate);
                row.AddCell(column++).Date(purchase.Holding.ValueDate);
                row.AddCell(column++).Formula($"E{rowIndex}*H{rowIndex}");
            }

            firstRow.AddCell(column++).MergeBelow(mergedRows).DateTime(sale.Timestamp);
            firstRow.AddCell(column++).MergeBelow(mergedRows).Integer(sale.Quantity);
            firstRow.AddCell(column++).MergeBelow(mergedRows).Currency(sale.UnitPrice);
            firstRow.AddCell(column++).MergeBelow(mergedRows).Text(sale.Currency);
            firstRow.AddCell(column++).MergeBelow(mergedRows).Currency(sale.UnitValue);
            firstRow.AddCell(column++).MergeBelow(mergedRows).Currency(sale.ExchangeRate);
            firstRow.AddCell(column++).MergeBelow(mergedRows).Date(sale.ValueDate);
            firstRow.AddCell(column++).MergeBelow(mergedRows).Formula($"M{firstRow.RowNum + 1}*P{firstRow.RowNum + 1}");
            firstRow.AddCell(column++).MergeBelow(mergedRows).Formula($"S{firstRow.RowNum + 1}-SUM(K{firstRow.RowNum + 1}:K{rowIndex})");
        }

        var sumRow = sheet.CreateRow(rowIndex);
        sumRow.AddCell(18).Header().Text("Suma");
        sumRow.AddCell(19).Header().Formula($"SUM(T4:T{rowIndex})");

        sheet.Autosize([1,2,3,9,11,17]);
    }
}
