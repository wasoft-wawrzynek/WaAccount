using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;

namespace WaBookkeep.Reports;

internal static class WorkbookExtensions
{
    public static ISheet AddSheet(this IWorkbook workbook, string sheetName, int columns)
    {
        var sheet = workbook.CreateSheet(sheetName);
        sheet.Title(sheetName, columns);
        return sheet;
    }

    public static ISheet Autosize(this ISheet sheet, int[] columns)
    {
        foreach(var column in columns)
        {
            sheet.AutoSizeColumn(column);
        }
        return sheet;
    }

    public static ICell AddCell(this IRow row, int column) => row.CreateCell(column);

    private static ICell Title(this ICell cell)
    {
        cell.CellStyle = GetTitleStyle(cell.Sheet.Workbook);
        return cell;
    }

    public static ICell Header(this ICell cell)
    {
        cell.CellStyle = GetHeaderStyle(cell.Row.Sheet.Workbook);
        return cell;
    }

    public static ICell Text(this ICell cell, string value)
    {
        cell.SetCellValue(value);
        return cell;
    }

    public static ICell Integer(this ICell cell, int value)
    {
        cell.SetCellValue(value);
        return cell;
    }

    public static ICell Formula(this ICell cell, string value)
    {
        cell.SetCellFormula(value);
        return cell;
    }

    public static ICell Currency(this ICell cell, decimal? value = null)
    {
        if (cell.CellStyle == null)
        {
            cell.CellStyle = (XSSFCellStyle)cell.Sheet.Workbook.CreateCellStyle();
        }
        cell.CellStyle.DataFormat = cell.Sheet.Workbook.CreateDataFormat().GetFormat("#,##0.00");

        if (value.HasValue)
        {
            cell.SetCellValue((double)value.Value);
        }
        return cell;
    }

    public static ICell Date(this ICell cell, DateOnly value) => cell.Text(value.ToString("dd/MM/yyyy"));

    public static ICell DateTime(this ICell cell, DateTime value) => cell.Text(value.ToString("dd/MM/yyyy HH:mm"));

    private static ISheet Title(this ISheet sheet, string title, int width)
    {
        sheet.AddMergedRegion(new CellRangeAddress(0, 0, 0, width));

        var titleRow = sheet.CreateRow(0);
        titleRow.Height = 450;
        titleRow.AddCell(0).Title().Text(title);

        return sheet;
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

    private static ICellStyle GetHeaderStyle(IWorkbook workbook)
    {
        XSSFCellStyle headerStyle = (XSSFCellStyle)workbook.CreateCellStyle();
        headerStyle.Alignment = HorizontalAlignment.Center;
        headerStyle.VerticalAlignment = VerticalAlignment.Center;
        headerStyle.SetFillForegroundColor(new XSSFColor([182, 215, 168]));
        headerStyle.FillPattern = FillPattern.SolidForeground;
        headerStyle.WrapText = true;
        return headerStyle;
    }
}
