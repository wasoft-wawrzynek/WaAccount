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

    public byte[] GenerateXls(string cultureName = "pl-pl")
    {
        var culture = string.IsNullOrEmpty(cultureName) ? CultureInfo.InvariantCulture : new CultureInfo(cultureName);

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
        CreateTitleCell(sheet, "Dywidendy", 6);

        var headerRow = sheet.CreateRow(1);
        var subHeaderRow = sheet.CreateRow(2);

        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 0, 0));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 1, 2));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 3, 4));
        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 5, 5));
        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 6, 6));

        CreateHeaderCell(headerRow, 0, "Data");
        CreateHeaderCell(headerRow, 1, "Produkt");
        CreateHeaderCell(subHeaderRow, 1, "Nazwa");
        CreateHeaderCell(subHeaderRow, 2, "ISIN");
        CreateHeaderCell(headerRow, 3, "Przychód");
        CreateHeaderCell(subHeaderRow, 3, "Kwota");
        CreateHeaderCell(subHeaderRow, 4, "Waluta");
        CreateHeaderCell(headerRow, 5, "Data kursu NBP");
        CreateHeaderCell(headerRow, 6, "Wartość [PLN]");

        var rowIndex = 3;
        foreach (var item in _dividends)
        {
            var row = sheet.CreateRow(rowIndex++);
            CreateDateCell(row, 0, item.payDate);
            row.CreateCell(1).SetCellValue(item.productName);
            row.CreateCell(2).SetCellValue(item.productIsin);
            var amountCell = row.CreateCell(3);
            amountCell.CellStyle = GetAmountCellStyle(workbook);
            amountCell.SetCellValue((double)item.amount);
            row.CreateCell(4).SetCellValue(item.currency);
            CreateDateCell(row, 5, item.exchangeDate);
            var valueCell = row.CreateCell(6);
            valueCell.CellStyle = GetAmountCellStyle(workbook);
            valueCell.SetCellValue((double)item.value);
        }

        var sumRow = sheet.CreateRow(rowIndex);
        CreateHeaderCell(sumRow, 5, "Suma");
        var sumCell = CreateHeaderCell(sumRow, 6, "", true);
        sumCell.SetCellFormula($"SUM(G3:G{rowIndex})");

        sheet.AutoSizeColumn(0);
        sheet.AutoSizeColumn(1);
        sheet.AutoSizeColumn(2);
        sheet.AutoSizeColumn(5);
    }

    private void AddFeesSheet(IWorkbook workbook)
    {
        var sheet = workbook.CreateSheet("Opłaty transakcyjne");
        CreateTitleCell(sheet, "Opłaty transakcyjne", 5);

        var headerRow = sheet.CreateRow(1);
        CreateHeaderCell(headerRow, 0, "Data");
        CreateHeaderCell(headerRow, 1, "Opis");
        CreateHeaderCell(headerRow, 2, "Kwota");
        CreateHeaderCell(headerRow, 3, "Waluta");
        CreateHeaderCell(headerRow, 4, "Data kursu NBP");
        CreateHeaderCell(headerRow, 5, "Wartość [PLN]");

        var rowIndex = 2;
        foreach (var item in _fees)
        {
            var row = sheet.CreateRow(rowIndex++);
            CreateDateCell(row, 0, item.payDate);
            row.CreateCell(1).SetCellValue(item.description);
            CreateAmountCell(workbook, row, 2, item.amount);
            row.CreateCell(3).SetCellValue(item.currency);
            CreateDateCell(row, 4, item.exchangeDate);
            CreateAmountCell(workbook, row, 5, item.value);
        }

        var sumRow = sheet.CreateRow(rowIndex);
        CreateHeaderCell(sumRow, 4, "Suma");
        var sumCell = CreateHeaderCell(sumRow, 5, "", true);
        sumCell.SetCellFormula($"SUM(F3:F{rowIndex})");

        sheet.AutoSizeColumn(0);
        sheet.AutoSizeColumn(1);
        sheet.AutoSizeColumn(4);
    }

    private void AddSalesSheet(IWorkbook workbook)
    {
        var sheet = workbook.CreateSheet("Sprzedaż");
        CreateTitleCell(sheet, "Sprzedaż", 15);

        var headerRow = sheet.CreateRow(1);
        var subHeaderRow = sheet.CreateRow(2);

        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 0, 2));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 3, 8));
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 9, 14));
        sheet.AddMergedRegion(new CellRangeAddress(1, 2, 15, 15));

        // Header
        CreateHeaderCell(headerRow, 0, "Dane produktu");
        CreateHeaderCell(headerRow, 3, "Dane zakupu");
        CreateHeaderCell(headerRow, 9, "Dane sprzedaży");
        CreateHeaderCell(headerRow, 15, "Zmiana");
        // Subheader
        CreateHeaderCell(subHeaderRow, 0, "Nazwa");
        CreateHeaderCell(subHeaderRow, 1, "ISIN");
        CreateHeaderCell(subHeaderRow, 2, "Ilość");
        CreateHeaderCell(subHeaderRow, 3, "Data");
        CreateHeaderCell(subHeaderRow, 4, "Cena jedn.");
        CreateHeaderCell(subHeaderRow, 5, "Waluta");
        CreateHeaderCell(subHeaderRow, 6, "Wartość jedn. [PLN]");
        CreateHeaderCell(subHeaderRow, 7, "Data kursu NBP");
        CreateHeaderCell(subHeaderRow, 8, "Wartość [PLN]");
        CreateHeaderCell(subHeaderRow, 9, "Data");
        CreateHeaderCell(subHeaderRow, 10, "Cena jedn.");
        CreateHeaderCell(subHeaderRow, 11, "Waluta");
        CreateHeaderCell(subHeaderRow, 12, "Wartość jedn. [PLN]");
        CreateHeaderCell(subHeaderRow, 13, "Data kursu NBP");
        CreateHeaderCell(subHeaderRow, 14, "Wartość [PLN]");


        var rowIndex = 3;
        foreach (var item in _sales)
        {
            var row = sheet.CreateRow(rowIndex++);
            // Product
            row.CreateCell(0).SetCellValue(item.ProductName);
            row.CreateCell(1).SetCellValue(item.ProductIsin);
            row.CreateCell(2).SetCellValue(item.Quantity);
            // Purchase
            row.CreateCell(3).SetCellValue(item.PurchaseDate.ToString("dd.MM.yyyy hh:mm"));
            CreateAmountCell(workbook, row, 4, item.PurchaseUnitPrice);
            row.CreateCell(5).SetCellValue(item.PurchaseCurrency);
            CreateAmountCell(workbook, row, 6, item.PurchaseUnitvalue);
            row.CreateCell(7).SetCellValue(item.PurchaseExchangeDate.ToString("dd.MM.yyyy"));
            CreateAmountCell(workbook, row, 8, item.PurchaseTotalValue);
            // Sale
            row.CreateCell(9).SetCellValue(item.SaleDate.ToString("dd.MM.yyyy hh:mm"));
            CreateAmountCell(workbook, row, 10, item.SaleUnitPrice);
            row.CreateCell(11).SetCellValue(item.SaleCurrency);
            CreateAmountCell(workbook, row, 12, item.SaleUnitvalue);
            row.CreateCell(13).SetCellValue(item.SaleExchangeDate.ToString("dd.MM.yyyy"));
            CreateAmountCell(workbook, row, 14, item.SaleTotalValue);

            CreateAmountCell(workbook, row, 15, item.Difference);
        }

        var sumRow = sheet.CreateRow(rowIndex);
        CreateHeaderCell(sumRow, 14, "Suma");
        var sumCell = CreateHeaderCell(sumRow, 15, "", true);
        sumCell.SetCellFormula($"SUM(P4:P{rowIndex})");

        sheet.AutoSizeColumn(0);
        sheet.AutoSizeColumn(1);
        sheet.AutoSizeColumn(2);
        sheet.AutoSizeColumn(3);
        sheet.AutoSizeColumn(7);
        sheet.AutoSizeColumn(9);
        sheet.AutoSizeColumn(13);
    }

    private static void CreateTitleCell(ISheet sheet, string title, int columns)
    {
        sheet.AddMergedRegion(new CellRangeAddress(0, 0, 0, columns));
        var titleRow = sheet.CreateRow(0);
        titleRow.Height = 450;
        var cell = titleRow.CreateCell(0);
        cell.CellStyle = GetTitleStyle(sheet.Workbook);
        cell.SetCellValue(title);
    }

    private static ICell CreateHeaderCell(IRow row, int column, string text, bool isAmount = false)
    {
        var cell = row.CreateCell(column);
        cell.CellStyle = GetHeaderStyle(row.Sheet.Workbook, isAmount);
        cell.SetCellValue(text);
        return cell;
    }

    private static ICellStyle GetTitleStyle(IWorkbook workbook)
    {
        XSSFCellStyle titleStyle = (XSSFCellStyle)workbook.CreateCellStyle();
        titleStyle.Alignment = HorizontalAlignment.Center;
        titleStyle.VerticalAlignment = VerticalAlignment.Center;
        titleStyle.SetFillForegroundColor(new XSSFColor([106, 168, 79]));
        titleStyle.FillPattern = FillPattern.SolidForeground;
        return titleStyle;
    }

    private static ICellStyle GetHeaderStyle(IWorkbook workbook, bool isAmount = false)
    {
        XSSFCellStyle headerStyle = (XSSFCellStyle)workbook.CreateCellStyle();
        headerStyle.Alignment = HorizontalAlignment.Center;
        headerStyle.VerticalAlignment = VerticalAlignment.Center;
        headerStyle.SetFillForegroundColor(new XSSFColor([182, 215, 168]));
        headerStyle.FillPattern = FillPattern.SolidForeground;
        headerStyle.WrapText = true;
        if (isAmount)
        {
            headerStyle.DataFormat = workbook.CreateDataFormat().GetFormat("#,##0.00");
        }
        return headerStyle;
    }

    private static ICellStyle GetAmountCellStyle(IWorkbook workbook)
    {
        var style = workbook.CreateCellStyle();
        style.DataFormat = workbook.CreateDataFormat().GetFormat("#,##0.00");
        return style;
    }

    private static void CreateAmountCell(IWorkbook workbook, IRow row, int column, decimal value)
    {
        var amountCell = row.CreateCell(column);
        amountCell.CellStyle = GetAmountCellStyle(workbook);
        amountCell.SetCellValue((double)value);
    }

    private static void CreateDateCell(IRow row, int column, DateOnly value)
    {
        var amountCell = row.CreateCell(column);
        amountCell.SetCellValue(value.ToString("dd/MM/yyyy"));
    }

    private static void CreateDateTimeCell(IRow row, int column, DateTime value)
    {
        var amountCell = row.CreateCell(column);
        amountCell.SetCellValue(value.ToString("dd/MM/yyyy HH:mm"));
    }
}
