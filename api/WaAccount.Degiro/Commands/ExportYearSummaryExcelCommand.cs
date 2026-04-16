using ClosedXML.Excel;
using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Degiro.Queries;
using WaAccount.Degiro.Dto;

namespace WaAccount.Degiro.Commands;

public record ExportYearSummaryExcelCommand(string UserId, int Year) : IRequest<YearExcelExportFile>;

public class ExportYearSummaryExcelCommandHandler(ILogger<ExportYearSummaryExcelCommandHandler> logger, ISender sender) : IRequestHandler<ExportYearSummaryExcelCommand, YearExcelExportFile>
{
	private const string SpreadsheetFontFamily = "Comfortaa";
	private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

	public async Task<YearExcelExportFile> Handle(ExportYearSummaryExcelCommand request, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(request.UserId))
		{
			throw new InvalidOperationException("User id is required for export.");
		}

		if (request.Year is < 1900 or > 3000)
		{
			throw new ArgumentOutOfRangeException(nameof(request.Year), "Year must be between 1900 and 3000.");
		}

		logger.LogInformation("Starting Degiro Excel year export for user {UserId}, year {Year}", request.UserId, request.Year);

		var sales = (await sender.Send(new GetSalesQuery(request.UserId), cancellationToken)).Where(sale => sale.TransactionDate.Year == request.Year).OrderBy(sale => sale.TransactionDate).ToList();
		var dividends = (await sender.Send(new GetDividendHistoryQuery(request.UserId), cancellationToken)).Where(dividend => dividend.TransactionDate.Year == request.Year).OrderBy(dividend => dividend.TransactionDate).ToList();
		var fees = (await sender.Send(new GetFeeHistoryQuery(request.UserId), cancellationToken)).Where(fee => fee.TransactionDate.Year == request.Year).OrderBy(fee => fee.TransactionDate).ToList();
		var pitSummaries = await sender.Send(new GetPitYearSummariesQuery(request.UserId), cancellationToken);

		using var workbook = new XLWorkbook();

		var salesSumRow = WriteSalesWorksheet(workbook.Worksheets.Add("Sprzedaże"), sales);
		var dividendsSumRow = WriteDividendsWorksheet(workbook.Worksheets.Add("Dywidendy"), dividends);
		var feesSumRow = WriteFeesWorksheet(workbook.Worksheets.Add("Opłaty"), fees);
		var lossSumRow = WriteLossCarryforwardWorksheet(workbook.Worksheets.Add("Straty z lat ubiegłych"), request.Year, pitSummaries);
		WritePit38Worksheet(workbook.Worksheets.Add("Rozliczenie PIT-38"), request.Year, salesSumRow, dividendsSumRow, feesSumRow, lossSumRow);

		using var stream = new MemoryStream();
		workbook.SaveAs(stream);

		logger.LogInformation("Degiro Excel export completed for user {UserId}, year {Year}", request.UserId, request.Year);

		return new YearExcelExportFile
		{
			Content = stream.ToArray(),
			FileName = $"Degiro_{request.Year}.xlsx",
			ContentType = ExcelContentType
		};
	}

	private static int WriteSalesWorksheet(IXLWorksheet worksheet, IReadOnlyCollection<SaleDetails> sales)
	{
		worksheet.Cell(1, 1).Value = "Produkt";
		worksheet.Cell(1, 4).Value = "Zakup";
		worksheet.Cell(1, 11).Value = "Sprzedaż";
		worksheet.Cell(1, 18).Value = "Wynik";

		worksheet.Range(1, 1, 1, 3).Merge();
		worksheet.Range(1, 4, 1, 10).Merge();
		worksheet.Range(1, 11, 1, 17).Merge();
		worksheet.Range(1, 18, 1, 21).Merge();

		var headers = new[]
		{
			"Data sprzedaży", "Produkt", "ISIN",
			"Data zakupu lota", "Ilość z lota", "Cena zakupu/jedn.", "Waluta zakupu", "Kurs wymiany", "Data kursu wymiany NBP", "Wartość zakupu [PLN]",
			"Ilość sprzedana", "Cena sprzedaży/jedn.", "Waluta sprzedaży", "Kurs wymiany", "Data kursu wymiany NBP", "Wartość sprzedaży", "Wartość sprzedaży [PLN]",
			"Wynik/jedn.", "Wynik/jedn. [PLN]", "Wynik całkowity", "Wynik całkowity [PLN]"
		};

		for (var col = 1; col <= headers.Length; col++)
		{
			worksheet.Cell(2, col).Value = headers[col - 1];
		}

		var currentRow = 3;
		foreach (var sale in sales)
		{
			var saleQuantity = sale.Allocations.Count > 0 ? sale.Allocations.Sum(allocation => allocation.QuantitySold) : sale.Quantity ?? 0m;

			if (sale.Allocations.Count == 0)
			{
				worksheet.Cell(currentRow, 1).Value = sale.TransactionDate.ToString("yyyy-MM-dd");
				worksheet.Cell(currentRow, 2).Value = sale.ProductName ?? string.Empty;
				worksheet.Cell(currentRow, 3).Value = sale.ProductIsin ?? string.Empty;
				worksheet.Cell(currentRow, 11).Value = saleQuantity;
				worksheet.Cell(currentRow, 12).Value = sale.Price ?? 0m;
				worksheet.Cell(currentRow, 13).Value = sale.CurrencyCode;
				worksheet.Cell(currentRow, 14).Value = sale.ExchangeRate?.Rate ?? 0m;
				worksheet.Cell(currentRow, 15).Value = FormatDate(sale.ExchangeRate?.PublishDate);
				worksheet.Cell(currentRow, 16).Value = sale.Amount;
				worksheet.Cell(currentRow, 17).Value = ConvertAmountToPln(sale.Amount, sale.CurrencyCode, sale.ExchangeRate?.Rate);
				worksheet.Cell(currentRow, 20).Value = sale.TotalResult;
				worksheet.Cell(currentRow, 21).Value = sale.TotalResultPln;

				currentRow++;
				continue;
			}

			var startRow = currentRow;
			foreach (var allocation in sale.Allocations)
			{
				worksheet.Cell(currentRow, 1).Value = sale.TransactionDate.ToString("yyyy-MM-dd");
				worksheet.Cell(currentRow, 2).Value = sale.ProductName ?? string.Empty;
				worksheet.Cell(currentRow, 3).Value = sale.ProductIsin ?? string.Empty;

				worksheet.Cell(currentRow, 4).Value = allocation.PurchaseDate.ToString("yyyy-MM-dd");
				worksheet.Cell(currentRow, 5).Value = allocation.QuantitySold;
				worksheet.Cell(currentRow, 6).Value = allocation.PurchasePricePerUnit;
				worksheet.Cell(currentRow, 7).Value = allocation.PurchaseExchangeRate?.CurrencyCode ?? sale.CurrencyCode;
				worksheet.Cell(currentRow, 8).Value = allocation.PurchaseExchangeRate?.Rate ?? 0m;
				worksheet.Cell(currentRow, 9).Value = FormatDate(allocation.PurchaseExchangeRate?.PublishDate);
				worksheet.Cell(currentRow, 10).Value = ConvertAmountToPln(allocation.QuantitySold * allocation.PurchasePricePerUnit, allocation.PurchaseExchangeRate?.CurrencyCode ?? sale.CurrencyCode, allocation.PurchaseExchangeRate?.Rate);

				worksheet.Cell(currentRow, 11).Value = saleQuantity;
				worksheet.Cell(currentRow, 12).Value = sale.Price ?? 0m;
				worksheet.Cell(currentRow, 13).Value = sale.CurrencyCode;
				worksheet.Cell(currentRow, 14).Value = sale.ExchangeRate?.Rate ?? 0m;
				worksheet.Cell(currentRow, 15).Value = FormatDate(sale.ExchangeRate?.PublishDate);
				worksheet.Cell(currentRow, 16).Value = sale.Amount;
				worksheet.Cell(currentRow, 17).Value = ConvertAmountToPln(sale.Amount, sale.CurrencyCode, sale.ExchangeRate?.Rate);

				worksheet.Cell(currentRow, 18).Value = allocation.ResultPerUnit;
				worksheet.Cell(currentRow, 19).Value = allocation.ResultPerUnitPln;
				worksheet.Cell(currentRow, 20).Value = allocation.TotalResult;
				worksheet.Cell(currentRow, 21).Value = allocation.TotalResultPln;

				currentRow++;
			}

			if (sale.Allocations.Count > 1)
			{
				for (var col = 1; col <= 3; col++)
				{
					worksheet.Range(startRow, col, currentRow - 1, col).Merge();
				}

				for (var col = 11; col <= 17; col++)
				{
					worksheet.Range(startRow, col, currentRow - 1, col).Merge();
				}
			}
		}

		var sumRow = currentRow;
		worksheet.Cell(sumRow, 10).FormulaA1 = $"SUM(J3:J{sumRow - 1})";
		worksheet.Cell(sumRow, 17).FormulaA1 = $"SUM(Q3:Q{sumRow - 1})";
		worksheet.Cell(sumRow, 21).FormulaA1 = $"SUM(U3:U{sumRow - 1})";

		ApplyBaseStyles(worksheet, sumRow, 21, 2);
		worksheet.Range(3, 10, sumRow, 10).Style.NumberFormat.Format = "0.00";
		worksheet.Range(3, 16, sumRow, 17).Style.NumberFormat.Format = "0.00";
		worksheet.Range(3, 18, sumRow, 21).Style.NumberFormat.Format = "0.00";
		worksheet.Columns(1, 21).AdjustToContents();
		return sumRow;
	}

	private static int WriteDividendsWorksheet(IXLWorksheet worksheet, IReadOnlyCollection<Dividend> dividends)
	{
		var headers = new[] { "Data", "Produkt", "ISIN", "Opis", "Waluta", "Kwota", "Kurs FX", "Data kursu FX", "Data publikacji FX", "Kwota [PLN]" };

		for (var col = 1; col <= headers.Length; col++)
		{
			worksheet.Cell(1, col).Value = headers[col - 1];
		}

		var currentRow = 2;
		foreach (var dividend in dividends)
		{
			worksheet.Cell(currentRow, 1).Value = dividend.TransactionDate.ToString("yyyy-MM-dd");
			worksheet.Cell(currentRow, 2).Value = dividend.ProductName ?? string.Empty;
			worksheet.Cell(currentRow, 3).Value = dividend.ProductIsin ?? string.Empty;
			worksheet.Cell(currentRow, 4).Value = dividend.Description ?? string.Empty;
			worksheet.Cell(currentRow, 5).Value = dividend.CurrencyCode;
			worksheet.Cell(currentRow, 6).Value = dividend.Amount;
			worksheet.Cell(currentRow, 7).Value = dividend.ExchangeRate?.Rate ?? 0m;
			worksheet.Cell(currentRow, 8).Value = FormatDate(dividend.ExchangeRate?.RateDate);
			worksheet.Cell(currentRow, 9).Value = FormatDate(dividend.ExchangeRate?.PublishDate);
			worksheet.Cell(currentRow, 10).Value = ConvertAmountToPln(dividend.Amount, dividend.CurrencyCode, dividend.ExchangeRate?.Rate);
			currentRow++;
		}

		var sumRow = currentRow;
		worksheet.Cell(sumRow, 10).FormulaA1 = $"SUM(J2:J{sumRow - 1})";

		ApplyBaseStyles(worksheet, sumRow, 10, 1);
		worksheet.Range(2, 10, sumRow, 10).Style.NumberFormat.Format = "0.00";
		worksheet.Columns(1, 10).AdjustToContents();
		return sumRow;
	}

	private static int WriteFeesWorksheet(IXLWorksheet worksheet, IReadOnlyCollection<Fee> fees)
	{
		var headers = new[] { "Data", "Produkt", "ISIN", "Opis", "Waluta", "Kwota", "Kurs FX", "Data kursu FX", "Data publikacji FX", "Kwota [PLN]" };

		for (var col = 1; col <= headers.Length; col++)
		{
			worksheet.Cell(1, col).Value = headers[col - 1];
		}

		var currentRow = 2;
		foreach (var fee in fees)
		{
			worksheet.Cell(currentRow, 1).Value = fee.TransactionDate.ToString("yyyy-MM-dd");
			worksheet.Cell(currentRow, 2).Value = fee.ProductName ?? string.Empty;
			worksheet.Cell(currentRow, 3).Value = fee.ProductIsin ?? string.Empty;
			worksheet.Cell(currentRow, 4).Value = fee.Description ?? string.Empty;
			worksheet.Cell(currentRow, 5).Value = fee.CurrencyCode;
			worksheet.Cell(currentRow, 6).Value = fee.Amount;
			worksheet.Cell(currentRow, 7).Value = fee.ExchangeRate?.Rate ?? 0m;
			worksheet.Cell(currentRow, 8).Value = FormatDate(fee.ExchangeRate?.RateDate);
			worksheet.Cell(currentRow, 9).Value = FormatDate(fee.ExchangeRate?.PublishDate);
			worksheet.Cell(currentRow, 10).Value = ConvertAmountToPln(fee.Amount, fee.CurrencyCode, fee.ExchangeRate?.Rate);
			currentRow++;
		}

		var sumRow = currentRow;
		worksheet.Cell(sumRow, 10).FormulaA1 = $"SUM(J2:J{sumRow - 1})";

		ApplyBaseStyles(worksheet, sumRow, 10, 1);
		worksheet.Range(2, 10, sumRow, 10).Style.NumberFormat.Format = "0.00";
		worksheet.Columns(1, 10).AdjustToContents();
		return sumRow;
	}

	private static int WriteLossCarryforwardWorksheet(IXLWorksheet worksheet, int year, IReadOnlyList<PitYearSummary> pitSummaries)
	{
		var headers = new[] { "Rok", "Wynik netto [PLN]", "Kwota straty [PLN]", "Już rozliczone [PLN]", "Rozliczone w tym roku [PLN]" };
		for (var col = 1; col <= headers.Length; col++)
		{
			worksheet.Cell(1, col).Value = headers[col - 1];
		}

		var currentYearSummary = pitSummaries.FirstOrDefault(s => s.Year == year);
		var currentSettlements = currentYearSummary?.CapitalGains.PreviousYearLosses ?? [];

		var currentRow = 2;
		for (var priorYear = year - 1; priorYear >= year - 5; priorYear--)
		{
			var priorSummary = pitSummaries.FirstOrDefault(s => s.Year == priorYear);
			var netResult = priorSummary != null ? priorSummary.CapitalGains.SalesRevenuePln - priorSummary.CapitalGains.TaxDeductibleCostsPln : 0m;

			worksheet.Cell(currentRow, 1).Value = priorYear;
			worksheet.Cell(currentRow, 2).Value = netResult;

			if (netResult >= 0)
			{
				worksheet.Cell(currentRow, 3).Value = 0m;
				worksheet.Cell(currentRow, 4).Value = 0m;
				worksheet.Cell(currentRow, 5).Value = 0m;
			}
			else
			{
				var settlement = currentSettlements.FirstOrDefault(l => l.Year == priorYear);
				var lossAmount = settlement?.LossAmountPln ?? pitSummaries.SelectMany(s => s.CapitalGains.PreviousYearLosses).FirstOrDefault(l => l.Year == priorYear)?.LossAmountPln ?? Math.Abs(netResult);
				var alreadySettled = settlement?.AlreadySettledPln ?? pitSummaries.Where(s => s.Year > priorYear && s.Year < year).SelectMany(s => s.CapitalGains.PreviousYearLosses).Where(l => l.Year == priorYear).Sum(l => l.SettledThisYearPln);
				var settledThisYear = settlement?.SettledThisYearPln ?? 0m;

				worksheet.Cell(currentRow, 3).Value = lossAmount;
				worksheet.Cell(currentRow, 4).Value = alreadySettled;
				worksheet.Cell(currentRow, 5).Value = settledThisYear;
			}

			currentRow++;
		}

		var sumRow = currentRow;
		worksheet.Cell(sumRow, 5).FormulaA1 = $"SUM(E2:E{sumRow - 1})";

		ApplyBaseStyles(worksheet, sumRow, 5, 1);
		worksheet.Range(2, 2, sumRow, 5).Style.NumberFormat.Format = "0.00";
		worksheet.Columns(1, 5).AdjustToContents();
		return sumRow;
	}

	private static void WritePit38Worksheet(IXLWorksheet worksheet, int year, int salesSumRow, int dividendsSumRow, int feesSumRow, int lossSumRow)
	{
		worksheet.Cell(1, 1).Value = $"Rozliczenie PIT-38 {year}";
		worksheet.Range(1, 1, 1, 2).Merge();

		worksheet.Cell(3, 1).Value = "Zestawienie składowych";
		worksheet.Range(3, 1, 3, 2).Merge();

		worksheet.Cell(4, 1).Value = "Przychód ze sprzedaży [PLN]";
		worksheet.Cell(4, 2).FormulaA1 = $"'Sprzedaże'!Q{salesSumRow}";

		worksheet.Cell(5, 1).Value = "Koszt sprzedaży [PLN]";
		worksheet.Cell(5, 2).FormulaA1 = $"'Sprzedaże'!J{salesSumRow}";

		worksheet.Cell(6, 1).Value = "Opłaty transakcyjne [PLN]";
		worksheet.Cell(6, 2).FormulaA1 = $"-'Opłaty'!J{feesSumRow}";

		worksheet.Cell(7, 1).Value = "Dywidendy [PLN]";
		worksheet.Cell(7, 2).FormulaA1 = $"'Dywidendy'!J{dividendsSumRow}";

		worksheet.Cell(8, 1).Value = "Straty z lat ubiegłych rozliczane w tym roku [PLN]";
		worksheet.Cell(8, 2).FormulaA1 = $"'Straty z lat ubiegłych'!E{lossSumRow}";

		worksheet.Cell(10, 1).Value = "Wartości do wpisania w PIT-38";
		worksheet.Range(10, 1, 10, 2).Merge();

		worksheet.Cell(11, 1).Value = "Sekcja C.2, pole 22 — Przychód ze sprzedaży";
		worksheet.Cell(11, 2).FormulaA1 = "B4";

		worksheet.Cell(12, 1).Value = "Sekcja C.2, pole 23 — Koszt uzyskania przychodu";
		worksheet.Cell(12, 2).FormulaA1 = "B5+B6";

		worksheet.Cell(13, 1).Value = "Sekcja C.2, pole 28 — Straty z lat ubiegłych";
		worksheet.Cell(13, 2).FormulaA1 = "B8";

		worksheet.Cell(14, 1).Value = "Sekcja G, pole 45 — Podatek od dywidend (19%)";
		worksheet.Cell(14, 2).FormulaA1 = "B7*0.19";

		worksheet.Cell(16, 1).Value = "Wynik netto ze sprzedaży";
		worksheet.Range(16, 1, 16, 2).Merge();

		worksheet.Cell(17, 1).Value = "Wynik netto ze sprzedaży [PLN]";
		worksheet.Cell(17, 2).FormulaA1 = "B11-B12-B13";

		var allRange = worksheet.Range(1, 1, 17, 2);
		allRange.Style.Font.FontName = SpreadsheetFontFamily;

		worksheet.Range(1, 1, 1, 2).Style.Font.Bold = true;
		worksheet.Range(1, 1, 1, 2).Style.Fill.BackgroundColor = XLColor.FromArgb(143, 196, 125);
		worksheet.Range(1, 1, 1, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		worksheet.Range(1, 1, 1, 2).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
		worksheet.Row(1).Height = 24;

		foreach (var sectionRow in new[] { 3, 10, 16 })
		{
			worksheet.Range(sectionRow, 1, sectionRow, 2).Style.Font.Bold = true;
			worksheet.Range(sectionRow, 1, sectionRow, 2).Style.Fill.BackgroundColor = XLColor.FromArgb(217, 234, 211);
			worksheet.Range(sectionRow, 1, sectionRow, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			worksheet.Range(sectionRow, 1, sectionRow, 2).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
		}

		worksheet.Range(4, 1, 8, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
		worksheet.Range(4, 2, 8, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Range(4, 2, 8, 2).Style.NumberFormat.Format = "0.00";

		worksheet.Range(11, 1, 14, 2).Style.Fill.BackgroundColor = XLColor.FromArgb(207, 226, 255);
		worksheet.Range(11, 1, 14, 2).Style.Font.Bold = true;
		worksheet.Range(11, 1, 14, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
		worksheet.Range(11, 2, 14, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Range(11, 2, 14, 2).Style.NumberFormat.Format = "0.00";

		worksheet.Range(17, 1, 17, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
		worksheet.Range(17, 2, 17, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Range(17, 2, 17, 2).Style.NumberFormat.Format = "0.00";

		worksheet.Column(1).Width = 50;
		worksheet.Column(2).Width = 20;
	}

	private static void ApplyBaseStyles(IXLWorksheet worksheet, int lastRow, int lastColumn, int headerRows)
	{
		var allRange = worksheet.Range(1, 1, lastRow, lastColumn);
		allRange.Style.Font.FontName = SpreadsheetFontFamily;

		var dataStartRow = headerRows + 1;
		if (lastRow >= dataStartRow)
		{
			var dataRange = worksheet.Range(dataStartRow, 1, lastRow, lastColumn);
			dataRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			dataRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
		}

		var headerRange = worksheet.Range(1, 1, headerRows, lastColumn);
		headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(143, 196, 125);
		headerRange.Style.Font.Bold = true;
		headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
		headerRange.Style.Alignment.WrapText = true;
	}

	private static string FormatDate(DateTime? date) => date?.ToString("yyyy-MM-dd") ?? string.Empty;

	private static decimal ConvertAmountToPln(decimal amount, string currencyCode, decimal? rate)
	{
		if (string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			return amount;
		}

		return rate.HasValue ? amount * rate.Value : 0m;
	}
}
