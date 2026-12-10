using Google.Apis.Sheets.v4.Data;
using Microsoft.Extensions.Options;
using WaAccount.Common.Google;
using WaAccount.Degiro.Configuration;
using WaAccount.Degiro.Dto;

namespace WaAccount.Degiro.Services.Export;

/// <summary>
/// One tax year of Degiro data to export; collections are already filtered to the year and ordered by date.
/// </summary>
public record YearSummaryData(int Year, IReadOnlyList<PitYearSummary> PitSummaries, IReadOnlyCollection<SaleDetails> Sales, IReadOnlyCollection<Dividend> Dividends, IReadOnlyCollection<Fee> Fees);

public interface IYearSummaryWriter
{
    /// <summary>
    /// Creates the year summary spreadsheet at the configured Drive path, fills its tabs and returns its id.
    /// </summary>
    Task<string> WriteAsync(YearSummaryData data, CancellationToken cancellationToken);
}

/// <summary>
/// Writes the PIT-38 year summary as a formatted Google spreadsheet (sales, dividends, fees, loss carryforward, PIT-38 tabs).
/// </summary>
public class YearSummaryWriter(IOptions<DegiroOptions> options, IGoogleDriveService drive, IGoogleSheetService sheets) : IYearSummaryWriter
{
    private const string SpreadsheetFontFamily = "Comfortaa";

    public async Task<string> WriteAsync(YearSummaryData data, CancellationToken cancellationToken)
    {
        var moduleOptions = options.Value;
        if (string.IsNullOrWhiteSpace(moduleOptions.BaseFolderId))
        {
            throw new InvalidOperationException("Degiro Google Drive base folder id is missing.");
        }

        if (string.IsNullOrWhiteSpace(moduleOptions.PitExportPathFormat))
        {
            throw new InvalidOperationException("Degiro year summary spreadsheet path format is missing.");
        }

        var (folderPath, spreadsheetName) = ResolvePath(moduleOptions.PitExportPathFormat, data.Year);

        var folderId = await drive.FindFolderPathAsync(moduleOptions.BaseFolderId, folderPath, true);
        if (string.IsNullOrWhiteSpace(folderId))
        {
            throw new InvalidOperationException($"Could not access or create target folder '{string.Join('/', folderPath)}'.");
        }

        var spreadsheetId = await drive.CreateSpreadsheetAsync(folderId, spreadsheetName, cancellationToken);
        if (string.IsNullOrWhiteSpace(spreadsheetId))
        {
            throw new InvalidOperationException("Could not access or create target spreadsheet.");
        }

        await PrepareAndFormatSheetsAsync(spreadsheetId, data, cancellationToken);
        return spreadsheetId;
    }

    private static (string[] FolderPath, string SpreadsheetName) ResolvePath(string pathFormat, int year)
    {
        var resolvedPath = pathFormat.Replace("{year}", year.ToString(), StringComparison.OrdinalIgnoreCase).Replace('\\', '/').Trim();
        if (resolvedPath.Contains('{') || resolvedPath.Contains('}'))
        {
            throw new InvalidOperationException($"Degiro year summary spreadsheet path format contains unknown macros: {pathFormat}");
        }

        var pathSegments = resolvedPath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (pathSegments.Length == 0)
        {
            throw new InvalidOperationException("Degiro year summary spreadsheet path format must include at least spreadsheet name.");
        }

        return (pathSegments[..^1], pathSegments[^1]);
    }

    private async Task PrepareAndFormatSheetsAsync(string spreadsheetId, YearSummaryData data, CancellationToken cancellationToken)
    {
        var tabs = await sheets.GetSheetTabsAsync(spreadsheetId, cancellationToken);
        var defaultSheetId = tabs.FirstOrDefault()?.SheetId ?? 0;

        var requests = new List<Request>
        {
            new() { UpdateSheetProperties = new UpdateSheetPropertiesRequest { Properties = new SheetProperties { SheetId = defaultSheetId, Title = "Sprzedaże" }, Fields = "title" } },
            new() { AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "Dywidendy" } } },
            new() { AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "Opłaty" } } },
            new() { AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "Straty z lat ubiegłych" } } },
            new() { AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "Rozliczenie PIT-38" } } }
        };

        await sheets.BatchUpdateAsync(spreadsheetId, requests, cancellationToken);

        var tabsAfter = await sheets.GetSheetTabsAsync(spreadsheetId, cancellationToken);
        int SheetIdOf(string title) => tabsAfter.FirstOrDefault(tab => tab.Title == title)?.SheetId ?? 0;

        var salesDataRows = data.Sales.Sum(s => s.Allocations.Count > 0 ? s.Allocations.Count : 1);
        var salesSumRow = salesDataRows + 3;
        var dividendsSumRow = data.Dividends.Count + 2;
        var feesSumRow = data.Fees.Count + 2;
        const int lossSumRow = 7;

        await WriteSalesSheetAsync(spreadsheetId, defaultSheetId, data.Sales, cancellationToken);
        await WriteDividendsSheetAsync(spreadsheetId, SheetIdOf("Dywidendy"), data.Dividends, cancellationToken);
        await WriteFeesSheetAsync(spreadsheetId, SheetIdOf("Opłaty"), data.Fees, cancellationToken);
        await WriteLossCarryforwardSheetAsync(spreadsheetId, SheetIdOf("Straty z lat ubiegłych"), data.Year, data.PitSummaries, cancellationToken);
        await WritePit38SheetAsync(spreadsheetId, SheetIdOf("Rozliczenie PIT-38"), data.Year, salesSumRow, dividendsSumRow, feesSumRow, lossSumRow, cancellationToken);
    }

    private async Task WriteSalesSheetAsync(string spreadsheetId, int sheetId, IReadOnlyCollection<SaleDetails> sales, CancellationToken cancellationToken)
    {
        var (values, mergeRanges) = BuildSalesRowsWithMerges(sales, sheetId);

        await sheets.UpdateValuesAsync(spreadsheetId, "Sprzedaże!A1", values, cancellationToken);

        var formatRequests = new List<Request>
        {
            new() { MergeCells = new MergeCellsRequest { Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 1, StartColumnIndex = 0, EndColumnIndex = 3 }, MergeType = "MERGE_ALL" } },
            new() { MergeCells = new MergeCellsRequest { Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 1, StartColumnIndex = 3, EndColumnIndex = 10 }, MergeType = "MERGE_ALL" } },
            new() { MergeCells = new MergeCellsRequest { Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 1, StartColumnIndex = 10, EndColumnIndex = 17 }, MergeType = "MERGE_ALL" } },
            new() { MergeCells = new MergeCellsRequest { Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 1, StartColumnIndex = 17, EndColumnIndex = 21 }, MergeType = "MERGE_ALL" } }
        };

        formatRequests.AddRange(mergeRanges.Select(range => new Request { MergeCells = new MergeCellsRequest { Range = range, MergeType = "MERGE_ALL" } }));

        formatRequests.Add(new Request
        {
            RepeatCell = new RepeatCellRequest
            {
                Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = values.Count, StartColumnIndex = 0, EndColumnIndex = 21 },
                Cell = new CellData { UserEnteredFormat = new CellFormat { TextFormat = new TextFormat { FontFamily = SpreadsheetFontFamily } } },
                Fields = "userEnteredFormat.textFormat.fontFamily"
            }
        });

        formatRequests.Add(new Request
        {
            RepeatCell = new RepeatCellRequest
            {
                Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 2, StartColumnIndex = 0, EndColumnIndex = 21 },
                Cell = new CellData
                {
                    UserEnteredFormat = new CellFormat
                    {
                        BackgroundColor = new Color { Red = 0.56f, Green = 0.77f, Blue = 0.49f },
                        TextFormat = new TextFormat { Bold = true, FontFamily = SpreadsheetFontFamily },
                        HorizontalAlignment = "CENTER",
                        VerticalAlignment = "MIDDLE",
                        WrapStrategy = "WRAP"
                    }
                },
                Fields = "userEnteredFormat(backgroundColor,textFormat,horizontalAlignment,verticalAlignment,wrapStrategy)"
            }
        });

        formatRequests.Add(new Request
        {
            RepeatCell = new RepeatCellRequest
            {
                Range = new GridRange { SheetId = sheetId, StartRowIndex = 2, EndRowIndex = values.Count, StartColumnIndex = 0, EndColumnIndex = 21 },
                Cell = new CellData
                {
                    UserEnteredFormat = new CellFormat
                    {
                        HorizontalAlignment = "CENTER",
                        VerticalAlignment = "MIDDLE"
                    }
                },
                Fields = "userEnteredFormat(horizontalAlignment,verticalAlignment)"
            }
        });

        formatRequests.Add(new Request
        {
            RepeatCell = new RepeatCellRequest
            {
                Range = new GridRange { SheetId = sheetId, StartRowIndex = 2, EndRowIndex = values.Count, StartColumnIndex = 17, EndColumnIndex = 21 },
                Cell = new CellData { UserEnteredFormat = new CellFormat { NumberFormat = new NumberFormat { Type = "NUMBER", Pattern = "0.00" } } },
                Fields = "userEnteredFormat.numberFormat"
            }
        });

        await sheets.BatchUpdateAsync(spreadsheetId, formatRequests, cancellationToken);
    }

    private async Task WriteDividendsSheetAsync(string spreadsheetId, int sheetId, IReadOnlyCollection<Dividend> dividends, CancellationToken cancellationToken)
    {
        var values = BuildDividendsRows(dividends);

        await sheets.UpdateValuesAsync(spreadsheetId, "Dywidendy!A1", values, cancellationToken);

        var formatRequests = new List<Request>
        {
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = values.Count, StartColumnIndex = 0, EndColumnIndex = 10 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { TextFormat = new TextFormat { FontFamily = SpreadsheetFontFamily } } },
                    Fields = "userEnteredFormat.textFormat.fontFamily"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 1, StartColumnIndex = 0, EndColumnIndex = 10 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            BackgroundColor = new Color { Red = 0.56f, Green = 0.77f, Blue = 0.49f },
                            TextFormat = new TextFormat { Bold = true, FontFamily = SpreadsheetFontFamily },
                            HorizontalAlignment = "CENTER",
                            VerticalAlignment = "MIDDLE",
                            WrapStrategy = "WRAP"
                        }
                    },
                    Fields = "userEnteredFormat(backgroundColor,textFormat,horizontalAlignment,verticalAlignment,wrapStrategy)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 1, EndRowIndex = values.Count, StartColumnIndex = 0, EndColumnIndex = 10 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            HorizontalAlignment = "CENTER",
                            VerticalAlignment = "MIDDLE"
                        }
                    },
                    Fields = "userEnteredFormat(horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 1, EndRowIndex = values.Count, StartColumnIndex = 9, EndColumnIndex = 10 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { NumberFormat = new NumberFormat { Type = "NUMBER", Pattern = "0.00" } } },
                    Fields = "userEnteredFormat.numberFormat"
                }
            }
        };

        await sheets.BatchUpdateAsync(spreadsheetId, formatRequests, cancellationToken);
    }

    private async Task WriteFeesSheetAsync(string spreadsheetId, int sheetId, IReadOnlyCollection<Fee> fees, CancellationToken cancellationToken)
    {
        var values = BuildFeesRows(fees);

        await sheets.UpdateValuesAsync(spreadsheetId, "Opłaty!A1", values, cancellationToken);

        var formatRequests = new List<Request>
        {
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = values.Count, StartColumnIndex = 0, EndColumnIndex = 10 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { TextFormat = new TextFormat { FontFamily = SpreadsheetFontFamily } } },
                    Fields = "userEnteredFormat.textFormat.fontFamily"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 1, StartColumnIndex = 0, EndColumnIndex = 10 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            BackgroundColor = new Color { Red = 0.56f, Green = 0.77f, Blue = 0.49f },
                            TextFormat = new TextFormat { Bold = true, FontFamily = SpreadsheetFontFamily },
                            HorizontalAlignment = "CENTER",
                            VerticalAlignment = "MIDDLE",
                            WrapStrategy = "WRAP"
                        }
                    },
                    Fields = "userEnteredFormat(backgroundColor,textFormat,horizontalAlignment,verticalAlignment,wrapStrategy)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 1, EndRowIndex = values.Count, StartColumnIndex = 0, EndColumnIndex = 10 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            HorizontalAlignment = "CENTER",
                            VerticalAlignment = "MIDDLE"
                        }
                    },
                    Fields = "userEnteredFormat(horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 1, EndRowIndex = values.Count, StartColumnIndex = 9, EndColumnIndex = 10 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { NumberFormat = new NumberFormat { Type = "NUMBER", Pattern = "0.00" } } },
                    Fields = "userEnteredFormat.numberFormat"
                }
            }
        };

        await sheets.BatchUpdateAsync(spreadsheetId, formatRequests, cancellationToken);
    }

    private static (IList<IList<object>> values, List<GridRange> mergeRanges) BuildSalesRowsWithMerges(IReadOnlyCollection<SaleDetails> sales, int sheetId)
    {
        var rows = new List<IList<object>>
        {
            new List<object>
            {
                "Produkt", string.Empty, string.Empty,
                "Zakup", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
                "Sprzedaż", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
                "Wynik", string.Empty, string.Empty, string.Empty
            },
            new List<object>
            {
                "Data sprzedaży", "Produkt", "ISIN",
                "Data zakupu lota", "Ilość z lota", "Cena zakupu/jedn.", "Waluta zakupu", "Kurs wymiany", "Data kursu wymiany NBP", "Wartość zakupu [PLN]",
                "Ilość sprzedana", "Cena sprzedaży/jedn.", "Waluta sprzedaży", "Kurs wymiany", "Data kursu wymiany NBP", "Wartość sprzedaży", "Wartość sprzedaży [PLN]",
                "Wynik/jedn.", "Wynik/jedn. [PLN]", "Wynik całkowity", "Wynik całkowity [PLN]"
            }
        };

        var mergeRanges = new List<GridRange>();
        var currentRow = 2;

        foreach (var sale in sales)
        {
            var saleQuantity = sale.Allocations.Count > 0 ? sale.Allocations.Sum(allocation => allocation.QuantitySold) : sale.Quantity ?? 0m;

            if (sale.Allocations.Count == 0)
            {
                rows.Add(new List<object>
                {
                    sale.TransactionDate.ToString("yyyy-MM-dd"), sale.ProductName ?? string.Empty, sale.ProductIsin ?? string.Empty,
                    string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
                    saleQuantity, sale.Price ?? 0m, sale.CurrencyCode, sale.ExchangeRate?.Rate ?? 0m, FormatDate(sale.ExchangeRate?.PublishDate), sale.Amount, ConvertAmountToPln(sale.Amount, sale.CurrencyCode, sale.ExchangeRate?.Rate),
                    string.Empty, string.Empty, sale.TotalResult, sale.TotalResultPln
                });
                currentRow++;
                continue;
            }

            var startRow = currentRow;
            foreach (var allocation in sale.Allocations)
            {
                rows.Add(new List<object>
                {
                    sale.TransactionDate.ToString("yyyy-MM-dd"), sale.ProductName ?? string.Empty, sale.ProductIsin ?? string.Empty,
                    allocation.PurchaseDate.ToString("yyyy-MM-dd"), allocation.QuantitySold, allocation.PurchasePricePerUnit, allocation.PurchaseExchangeRate?.CurrencyCode ?? sale.CurrencyCode,
                    allocation.PurchaseExchangeRate?.Rate ?? 0m, FormatDate(allocation.PurchaseExchangeRate?.PublishDate), ConvertAmountToPln(allocation.QuantitySold * allocation.PurchasePricePerUnit, allocation.PurchaseExchangeRate?.CurrencyCode ?? sale.CurrencyCode, allocation.PurchaseExchangeRate?.Rate),
                    saleQuantity, sale.Price ?? 0m, sale.CurrencyCode, sale.ExchangeRate?.Rate ?? 0m, FormatDate(sale.ExchangeRate?.PublishDate), sale.Amount, ConvertAmountToPln(sale.Amount, sale.CurrencyCode, sale.ExchangeRate?.Rate),
                    allocation.ResultPerUnit, allocation.ResultPerUnitPln, allocation.TotalResult, allocation.TotalResultPln
                });
                currentRow++;
            }

            if (sale.Allocations.Count > 1)
            {
                for (var col = 0; col < 3; col++)
                {
                    mergeRanges.Add(new GridRange { SheetId = sheetId, StartRowIndex = startRow, EndRowIndex = currentRow, StartColumnIndex = col, EndColumnIndex = col + 1 });
                }

                for (var col = 10; col < 17; col++)
                {
                    mergeRanges.Add(new GridRange { SheetId = sheetId, StartRowIndex = startRow, EndRowIndex = currentRow, StartColumnIndex = col, EndColumnIndex = col + 1 });
                }
            }
        }

        rows.Add(new List<object> { string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, $"=SUM(J3:J{rows.Count})", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, $"=SUM(Q3:Q{rows.Count})", string.Empty, string.Empty, string.Empty, $"=SUM(U3:U{rows.Count})" });

        return (rows, mergeRanges);
    }

    private static IList<IList<object>> BuildDividendsRows(IReadOnlyCollection<Dividend> dividends)
    {
        var rows = new List<IList<object>>
        {
            new List<object> { "Data", "Produkt", "ISIN", "Opis", "Waluta", "Kwota", "Kurs FX", "Data kursu FX", "Data publikacji FX", "Kwota [PLN]" }
        };

        foreach (var dividend in dividends)
        {
            rows.Add(new List<object>
            {
                dividend.TransactionDate.ToString("yyyy-MM-dd"), dividend.ProductName ?? string.Empty, dividend.ProductIsin ?? string.Empty, dividend.Description ?? string.Empty,
                dividend.CurrencyCode, dividend.Amount, dividend.ExchangeRate?.Rate ?? 0m, FormatDate(dividend.ExchangeRate?.RateDate), FormatDate(dividend.ExchangeRate?.PublishDate),
                ConvertAmountToPln(dividend.Amount, dividend.CurrencyCode, dividend.ExchangeRate?.Rate)
            });
        }

        rows.Add(new List<object> { string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, $"=SUM(J2:J{rows.Count})" });

        return rows;
    }

    private static IList<IList<object>> BuildFeesRows(IReadOnlyCollection<Fee> fees)
    {
        var rows = new List<IList<object>>
        {
            new List<object> { "Data", "Produkt", "ISIN", "Opis", "Waluta", "Kwota", "Kurs FX", "Data kursu FX", "Data publikacji FX", "Kwota [PLN]" }
        };

        foreach (var fee in fees)
        {
            rows.Add(new List<object>
            {
                fee.TransactionDate.ToString("yyyy-MM-dd"), fee.ProductName ?? string.Empty, fee.ProductIsin ?? string.Empty, fee.Description ?? string.Empty,
                fee.CurrencyCode, fee.Amount, fee.ExchangeRate?.Rate ?? 0m, FormatDate(fee.ExchangeRate?.RateDate), FormatDate(fee.ExchangeRate?.PublishDate),
                ConvertAmountToPln(fee.Amount, fee.CurrencyCode, fee.ExchangeRate?.Rate)
            });
        }

        rows.Add(new List<object> { string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, $"=SUM(J2:J{rows.Count})" });

        return rows;
    }

    private async Task WriteLossCarryforwardSheetAsync(string spreadsheetId, int sheetId, int year, IReadOnlyList<PitYearSummary> pitSummaries, CancellationToken cancellationToken)
    {
        var values = BuildLossCarryforwardRows(year, pitSummaries);

        await sheets.UpdateValuesAsync(spreadsheetId, "'Straty z lat ubiegłych'!A1", values, cancellationToken);

        var formatRequests = new List<Request>
        {
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = values.Count, StartColumnIndex = 0, EndColumnIndex = 5 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { TextFormat = new TextFormat { FontFamily = SpreadsheetFontFamily } } },
                    Fields = "userEnteredFormat.textFormat.fontFamily"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 1, StartColumnIndex = 0, EndColumnIndex = 5 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            BackgroundColor = new Color { Red = 0.56f, Green = 0.77f, Blue = 0.49f },
                            TextFormat = new TextFormat { Bold = true, FontFamily = SpreadsheetFontFamily },
                            HorizontalAlignment = "CENTER",
                            VerticalAlignment = "MIDDLE",
                            WrapStrategy = "WRAP"
                        }
                    },
                    Fields = "userEnteredFormat(backgroundColor,textFormat,horizontalAlignment,verticalAlignment,wrapStrategy)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 1, EndRowIndex = values.Count, StartColumnIndex = 0, EndColumnIndex = 5 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            HorizontalAlignment = "CENTER",
                            VerticalAlignment = "MIDDLE"
                        }
                    },
                    Fields = "userEnteredFormat(horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 1, EndRowIndex = values.Count, StartColumnIndex = 1, EndColumnIndex = 5 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { NumberFormat = new NumberFormat { Type = "NUMBER", Pattern = "0.00" } } },
                    Fields = "userEnteredFormat.numberFormat"
                }
            }
        };

        await sheets.BatchUpdateAsync(spreadsheetId, formatRequests, cancellationToken);
    }

    private static IList<IList<object>> BuildLossCarryforwardRows(int year, IReadOnlyList<PitYearSummary> pitSummaries)
    {
        var rows = new List<IList<object>>
        {
            new List<object> { "Rok", "Wynik netto [PLN]", "Kwota straty [PLN]", "Już rozliczone [PLN]", "Rozliczone w tym roku [PLN]" }
        };

        var currentYearSummary = pitSummaries.FirstOrDefault(s => s.Year == year);
        var currentSettlements = currentYearSummary?.CapitalGains.PreviousYearLosses ?? [];

        for (var priorYear = year - 1; priorYear >= year - 5; priorYear--)
        {
            var priorSummary = pitSummaries.FirstOrDefault(s => s.Year == priorYear);
            var netResult = priorSummary != null ? priorSummary.CapitalGains.SalesRevenuePln - priorSummary.CapitalGains.TaxDeductibleCostsPln : 0m;

            if (netResult >= 0)
            {
                rows.Add(new List<object> { priorYear, netResult, 0m, 0m, 0m });
                continue;
            }

            var settlement = currentSettlements.FirstOrDefault(l => l.Year == priorYear);
            var lossAmount = settlement?.LossAmountPln ?? pitSummaries.SelectMany(s => s.CapitalGains.PreviousYearLosses).FirstOrDefault(l => l.Year == priorYear)?.LossAmountPln ?? Math.Abs(netResult);
            var alreadySettled = settlement?.AlreadySettledPln ?? pitSummaries.Where(s => s.Year > priorYear && s.Year < year).SelectMany(s => s.CapitalGains.PreviousYearLosses).Where(l => l.Year == priorYear).Sum(l => l.SettledThisYearPln);
            var settledThisYear = settlement?.SettledThisYearPln ?? 0m;

            rows.Add(new List<object> { priorYear, netResult, lossAmount, alreadySettled, settledThisYear });
        }

        rows.Add(new List<object> { string.Empty, string.Empty, string.Empty, "Łącznie:", $"=SUM(E2:E{rows.Count})" });

        return rows;
    }

    private async Task WritePit38SheetAsync(string spreadsheetId, int sheetId, int year, int salesSumRow, int dividendsSumRow, int feesSumRow, int lossSumRow, CancellationToken cancellationToken)
    {
        var values = new List<IList<object>>
        {
            new List<object> { $"Rozliczenie PIT-38 {year}", string.Empty },
            new List<object> { string.Empty, string.Empty },
            new List<object> { "Zestawienie składowych", string.Empty },
            new List<object> { "Przychód ze sprzedaży [PLN]", $"='Sprzedaże'!Q{salesSumRow}" },
            new List<object> { "Koszt sprzedaży [PLN]", $"='Sprzedaże'!J{salesSumRow}" },
            new List<object> { "Opłaty transakcyjne [PLN]", $"=-'Opłaty'!J{feesSumRow}" },
            new List<object> { "Dywidendy [PLN]", $"='Dywidendy'!J{dividendsSumRow}" },
            new List<object> { "Straty z lat ubiegłych rozliczane w tym roku [PLN]", $"='Straty z lat ubiegłych'!E{lossSumRow}" },
            new List<object> { string.Empty, string.Empty },
            new List<object> { "Wartości do wpisania w PIT-38", string.Empty },
            new List<object> { "Sekcja C.2, pole 22 — Przychód ze sprzedaży", "=B4" },
            new List<object> { "Sekcja C.2, pole 23 — Koszt uzyskania przychodu", "=B5+B6" },
            new List<object> { "Sekcja C.2, pole 28 — Straty z lat ubiegłych", "=B8" },
            new List<object> { "Sekcja G, pole 45 — Podatek od dywidend (19%)", "=B7*0.19" },
            new List<object> { string.Empty, string.Empty },
            new List<object> { "Wynik netto ze sprzedaży", string.Empty },
            new List<object> { "Wynik netto ze sprzedaży [PLN]", "=B11-B12-B13" }
        };

        await sheets.UpdateValuesAsync(spreadsheetId, "'Rozliczenie PIT-38'!A1", values, cancellationToken);

        var formatRequests = new List<Request>
        {
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 17, StartColumnIndex = 0, EndColumnIndex = 2 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { TextFormat = new TextFormat { FontFamily = SpreadsheetFontFamily } } },
                    Fields = "userEnteredFormat.textFormat.fontFamily"
                }
            },
            new() { MergeCells = new MergeCellsRequest { Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 1, StartColumnIndex = 0, EndColumnIndex = 2 }, MergeType = "MERGE_ALL" } },
            new() { MergeCells = new MergeCellsRequest { Range = new GridRange { SheetId = sheetId, StartRowIndex = 2, EndRowIndex = 3, StartColumnIndex = 0, EndColumnIndex = 2 }, MergeType = "MERGE_ALL" } },
            new() { MergeCells = new MergeCellsRequest { Range = new GridRange { SheetId = sheetId, StartRowIndex = 9, EndRowIndex = 10, StartColumnIndex = 0, EndColumnIndex = 2 }, MergeType = "MERGE_ALL" } },
            new() { MergeCells = new MergeCellsRequest { Range = new GridRange { SheetId = sheetId, StartRowIndex = 15, EndRowIndex = 16, StartColumnIndex = 0, EndColumnIndex = 2 }, MergeType = "MERGE_ALL" } },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 0, EndRowIndex = 1, StartColumnIndex = 0, EndColumnIndex = 2 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            BackgroundColor = new Color { Red = 0.56f, Green = 0.77f, Blue = 0.49f },
                            TextFormat = new TextFormat { Bold = true, FontFamily = SpreadsheetFontFamily },
                            HorizontalAlignment = "CENTER",
                            VerticalAlignment = "MIDDLE"
                        }
                    },
                    Fields = "userEnteredFormat(backgroundColor,textFormat,horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 2, EndRowIndex = 3, StartColumnIndex = 0, EndColumnIndex = 2 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            BackgroundColor = new Color { Red = 0.85f, Green = 0.92f, Blue = 0.83f },
                            TextFormat = new TextFormat { Bold = true, FontFamily = SpreadsheetFontFamily },
                            HorizontalAlignment = "CENTER",
                            VerticalAlignment = "MIDDLE"
                        }
                    },
                    Fields = "userEnteredFormat(backgroundColor,textFormat,horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 9, EndRowIndex = 10, StartColumnIndex = 0, EndColumnIndex = 2 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            BackgroundColor = new Color { Red = 0.85f, Green = 0.92f, Blue = 0.83f },
                            TextFormat = new TextFormat { Bold = true, FontFamily = SpreadsheetFontFamily },
                            HorizontalAlignment = "CENTER",
                            VerticalAlignment = "MIDDLE"
                        }
                    },
                    Fields = "userEnteredFormat(backgroundColor,textFormat,horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 15, EndRowIndex = 16, StartColumnIndex = 0, EndColumnIndex = 2 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            BackgroundColor = new Color { Red = 0.85f, Green = 0.92f, Blue = 0.83f },
                            TextFormat = new TextFormat { Bold = true, FontFamily = SpreadsheetFontFamily },
                            HorizontalAlignment = "CENTER",
                            VerticalAlignment = "MIDDLE"
                        }
                    },
                    Fields = "userEnteredFormat(backgroundColor,textFormat,horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 3, EndRowIndex = 8, StartColumnIndex = 0, EndColumnIndex = 1 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { HorizontalAlignment = "LEFT", VerticalAlignment = "MIDDLE" } },
                    Fields = "userEnteredFormat(horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 3, EndRowIndex = 8, StartColumnIndex = 1, EndColumnIndex = 2 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { NumberFormat = new NumberFormat { Type = "NUMBER", Pattern = "0.00" }, HorizontalAlignment = "RIGHT", VerticalAlignment = "MIDDLE" } },
                    Fields = "userEnteredFormat(numberFormat,horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 10, EndRowIndex = 14, StartColumnIndex = 0, EndColumnIndex = 2 },
                    Cell = new CellData
                    {
                        UserEnteredFormat = new CellFormat
                        {
                            BackgroundColor = new Color { Red = 0.81f, Green = 0.89f, Blue = 1.0f },
                            TextFormat = new TextFormat { Bold = true, FontFamily = SpreadsheetFontFamily },
                            HorizontalAlignment = "LEFT",
                            VerticalAlignment = "MIDDLE"
                        }
                    },
                    Fields = "userEnteredFormat(backgroundColor,textFormat,horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 10, EndRowIndex = 14, StartColumnIndex = 1, EndColumnIndex = 2 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { NumberFormat = new NumberFormat { Type = "NUMBER", Pattern = "0.00" }, HorizontalAlignment = "RIGHT" } },
                    Fields = "userEnteredFormat(numberFormat,horizontalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 16, EndRowIndex = 17, StartColumnIndex = 0, EndColumnIndex = 1 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { HorizontalAlignment = "LEFT", VerticalAlignment = "MIDDLE" } },
                    Fields = "userEnteredFormat(horizontalAlignment,verticalAlignment)"
                }
            },
            new()
            {
                RepeatCell = new RepeatCellRequest
                {
                    Range = new GridRange { SheetId = sheetId, StartRowIndex = 16, EndRowIndex = 17, StartColumnIndex = 1, EndColumnIndex = 2 },
                    Cell = new CellData { UserEnteredFormat = new CellFormat { NumberFormat = new NumberFormat { Type = "NUMBER", Pattern = "0.00" }, HorizontalAlignment = "RIGHT", VerticalAlignment = "MIDDLE" } },
                    Fields = "userEnteredFormat(numberFormat,horizontalAlignment,verticalAlignment)"
                }
            }
        };

        await sheets.BatchUpdateAsync(spreadsheetId, formatRequests, cancellationToken);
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
