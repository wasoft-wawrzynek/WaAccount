using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Degiro.Configuration;
using WaAccount.Degiro.Queries;
using WaAccount.Degiro.Dto;
using File = Google.Apis.Drive.v3.Data.File;

namespace WaAccount.Degiro.Commands;

public record ExportYearSummaryCommand(string UserId, int Year) : IRequest<YearExportResult>;

public class ExportYearSummaryCommandHandler(ILogger<ExportYearSummaryCommandHandler> logger, ISender sender, IOptions<DegiroOptions> degiroOptions, IOptions<GoogleApiOptions> googleApiOptions) : IRequestHandler<ExportYearSummaryCommand, YearExportResult>
{
    private const string SpreadsheetFontFamily = "Comfortaa";

    public async Task<YearExportResult> Handle(ExportYearSummaryCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required for export.");
        }

        if (request.Year is < 1900 or > 3000)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Year), "Year must be between 1900 and 3000.");
        }

        var moduleOptions = degiroOptions.Value;
        var googleApi = googleApiOptions.Value;
        ValidateGoogleSettings(moduleOptions, googleApi);

        logger.LogInformation("Starting Degiro year export for user {UserId}, year {Year}", request.UserId, request.Year);

        var sales = (await sender.Send(new GetSalesQuery(request.UserId), cancellationToken)).Where(sale => sale.TransactionDate.Year == request.Year).OrderBy(sale => sale.TransactionDate).ToList();
        var dividends = (await sender.Send(new GetDividendHistoryQuery(request.UserId), cancellationToken)).Where(dividend => dividend.TransactionDate.Year == request.Year).OrderBy(dividend => dividend.TransactionDate).ToList();
        var fees = (await sender.Send(new GetFeeHistoryQuery(request.UserId), cancellationToken)).Where(fee => fee.TransactionDate.Year == request.Year).OrderBy(fee => fee.TransactionDate).ToList();
        var pitSummaries = await sender.Send(new GetPitYearSummariesQuery(request.UserId), cancellationToken);

        var credential = CreateCredential(googleApi, [DriveService.Scope.Drive, SheetsService.Scope.Spreadsheets]);
        using var driveService = new DriveService(new BaseClientService.Initializer { HttpClientInitializer = credential, ApplicationName = googleApi.ApplicationName });
        using var sheetsService = new SheetsService(new BaseClientService.Initializer { HttpClientInitializer = credential, ApplicationName = googleApi.ApplicationName });

        var spreadsheetId = await CreateSpreadsheetAtConfiguredPathAsync(driveService, moduleOptions.BaseFolderId, moduleOptions.PitExportPathFormat, request.Year, cancellationToken);

        if (string.IsNullOrWhiteSpace(spreadsheetId))
        {
            throw new InvalidOperationException("Could not access or create target spreadsheet.");
        }

        await PrepareAndFormatSheetsAsync(sheetsService, spreadsheetId, request.Year, pitSummaries, sales, dividends, fees, cancellationToken);

        logger.LogInformation("Degiro export completed for user {UserId}, year {Year}, spreadsheet {SpreadsheetId}", request.UserId, request.Year, spreadsheetId);

        return new YearExportResult
        {
            Year = request.Year,
            SpreadsheetUrl = $"https://docs.google.com/spreadsheets/d/{spreadsheetId}/edit",
            SalesCount = sales.Count,
            DividendsCount = dividends.Count,
            FeesCount = fees.Count
        };
    }

    private static UserCredential CreateCredential(GoogleApiOptions settings, string[] scopes)
    {
        var clientSecrets = new ClientSecrets { ClientId = settings.ClientId, ClientSecret = settings.ClientSecret };
        var tokenResponse = new TokenResponse { RefreshToken = settings.RefreshToken };
        var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer { ClientSecrets = clientSecrets, Scopes = scopes });
        return new UserCredential(flow, "user", tokenResponse);
    }

    private static void ValidateGoogleSettings(DegiroOptions moduleOptions, GoogleApiOptions googleApiOptions)
    {
        if (string.IsNullOrWhiteSpace(moduleOptions.BaseFolderId))
        {
            throw new InvalidOperationException("Degiro Google Drive base folder id is missing.");
        }

        if (string.IsNullOrWhiteSpace(moduleOptions.PitExportPathFormat))
        {
            throw new InvalidOperationException("Degiro year summary spreadsheet path format is missing.");
        }

        if (string.IsNullOrWhiteSpace(googleApiOptions.ClientId) || string.IsNullOrWhiteSpace(googleApiOptions.ClientSecret) || string.IsNullOrWhiteSpace(googleApiOptions.RefreshToken))
        {
            throw new InvalidOperationException("Degiro Google OAuth credentials are missing.");
        }
    }

    private static async Task<string?> CreateSpreadsheetAtConfiguredPathAsync(DriveService driveService, string baseFolderId, string pathFormat, int year, CancellationToken cancellationToken)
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

        var currentFolderId = baseFolderId;
        foreach (var folderName in pathSegments[..^1])
        {
            var folderId = await FindFolderAsync(driveService, currentFolderId, folderName, cancellationToken);
            if (string.IsNullOrWhiteSpace(folderId))
            {
                folderId = await CreateFolderAsync(driveService, currentFolderId, folderName, cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(folderId))
            {
                throw new InvalidOperationException($"Could not access or create target folder '{folderName}' in path '{resolvedPath}'.");
            }

            currentFolderId = folderId;
        }

        var spreadsheetName = pathSegments[^1];
        return await CreateSpreadsheetAsync(driveService, currentFolderId, spreadsheetName, cancellationToken);
    }

    private static async Task<string?> FindFolderAsync(DriveService driveService, string parentFolderId, string folderName, CancellationToken cancellationToken)
    {
        var request = driveService.Files.List();
        request.Q = $"'{parentFolderId}' in parents and trashed=false and mimeType='application/vnd.google-apps.folder' and name='{EscapeForQuery(folderName)}'";
        request.Fields = "files(id,name)";
        request.PageSize = 10;
        var response = await request.ExecuteAsync(cancellationToken);
        return response.Files?.FirstOrDefault()?.Id;
    }

    private static async Task<string?> CreateFolderAsync(DriveService driveService, string parentFolderId, string folderName, CancellationToken cancellationToken)
    {
        var metadata = new File { Name = folderName, MimeType = "application/vnd.google-apps.folder", Parents = [parentFolderId] };
        var request = driveService.Files.Create(metadata);
        request.Fields = "id";
        var folder = await request.ExecuteAsync(cancellationToken);
        return folder.Id;
    }

    private static async Task<string?> CreateSpreadsheetAsync(DriveService driveService, string parentFolderId, string spreadsheetName, CancellationToken cancellationToken)
    {
        var metadata = new File { Name = spreadsheetName, MimeType = "application/vnd.google-apps.spreadsheet", Parents = [parentFolderId] };
        var request = driveService.Files.Create(metadata);
        request.Fields = "id";
        var spreadsheet = await request.ExecuteAsync(cancellationToken);
        return spreadsheet.Id;
    }

    private static async Task PrepareAndFormatSheetsAsync(SheetsService sheetsService, string spreadsheetId, int year, IReadOnlyList<PitYearSummary> pitSummaries, IReadOnlyCollection<SaleDetails> sales, IReadOnlyCollection<Dividend> dividends, IReadOnlyCollection<Fee> fees, CancellationToken cancellationToken)
    {
        var getRequest = sheetsService.Spreadsheets.Get(spreadsheetId);
        getRequest.Fields = "sheets(properties(sheetId,title))";
        var spreadsheet = await getRequest.ExecuteAsync(cancellationToken);
        var defaultSheet = spreadsheet.Sheets?.FirstOrDefault();
        var defaultSheetId = defaultSheet?.Properties?.SheetId ?? 0;

        var requests = new List<Request>
        {
            new() { UpdateSheetProperties = new UpdateSheetPropertiesRequest { Properties = new SheetProperties { SheetId = defaultSheetId, Title = "Sprzedaże" }, Fields = "title" } },
            new() { AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "Dywidendy" } } },
            new() { AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "Opłaty" } } },
            new() { AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "Straty z lat ubiegłych" } } },
            new() { AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "Rozliczenie PIT-38" } } }
        };

        var batchUpdateRequest = new BatchUpdateSpreadsheetRequest { Requests = requests };
        await sheetsService.Spreadsheets.BatchUpdate(batchUpdateRequest, spreadsheetId).ExecuteAsync(cancellationToken);

        var getRequestAfter = sheetsService.Spreadsheets.Get(spreadsheetId);
        getRequestAfter.Fields = "sheets(properties(sheetId,title))";
        var spreadsheetAfter = await getRequestAfter.ExecuteAsync(cancellationToken);
        var dividendsSheetId = spreadsheetAfter.Sheets?.FirstOrDefault(s => s.Properties?.Title == "Dywidendy")?.Properties?.SheetId ?? 0;
        var feesSheetId = spreadsheetAfter.Sheets?.FirstOrDefault(s => s.Properties?.Title == "Opłaty")?.Properties?.SheetId ?? 0;
        var lossSheetId = spreadsheetAfter.Sheets?.FirstOrDefault(s => s.Properties?.Title == "Straty z lat ubiegłych")?.Properties?.SheetId ?? 0;
        var pit38SheetId = spreadsheetAfter.Sheets?.FirstOrDefault(s => s.Properties?.Title == "Rozliczenie PIT-38")?.Properties?.SheetId ?? 0;

        var salesDataRows = sales.Sum(s => s.Allocations.Count > 0 ? s.Allocations.Count : 1);
        var salesSumRow = salesDataRows + 3;
        var dividendsSumRow = dividends.Count + 2;
        var feesSumRow = fees.Count + 2;
        const int lossSumRow = 7;

        await WriteSalesSheetAsync(sheetsService, spreadsheetId, defaultSheetId, sales, cancellationToken);
        await WriteDividendsSheetAsync(sheetsService, spreadsheetId, dividendsSheetId, dividends, cancellationToken);
        await WriteFeesSheetAsync(sheetsService, spreadsheetId, feesSheetId, fees, cancellationToken);
        await WriteLossCarryforwardSheetAsync(sheetsService, spreadsheetId, lossSheetId, year, pitSummaries, cancellationToken);
        await WritePit38SheetAsync(sheetsService, spreadsheetId, pit38SheetId, year, salesSumRow, dividendsSumRow, feesSumRow, lossSumRow, cancellationToken);
    }

    private static async Task WriteSalesSheetAsync(SheetsService sheetsService, string spreadsheetId, int sheetId, IReadOnlyCollection<SaleDetails> sales, CancellationToken cancellationToken)
    {
        var (values, mergeRanges) = BuildSalesRowsWithMerges(sales, sheetId);

        var valueRange = new ValueRange { Values = values };
        var updateRequest = sheetsService.Spreadsheets.Values.Update(valueRange, spreadsheetId, "Sprzedaże!A1");
        updateRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
        await updateRequest.ExecuteAsync(cancellationToken);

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

        var batchUpdateRequest = new BatchUpdateSpreadsheetRequest { Requests = formatRequests };
        await sheetsService.Spreadsheets.BatchUpdate(batchUpdateRequest, spreadsheetId).ExecuteAsync(cancellationToken);
    }

    private static async Task WriteDividendsSheetAsync(SheetsService sheetsService, string spreadsheetId, int sheetId, IReadOnlyCollection<Dividend> dividends, CancellationToken cancellationToken)
    {
        var values = BuildDividendsRows(dividends);

        var valueRange = new ValueRange { Values = values };
        var updateRequest = sheetsService.Spreadsheets.Values.Update(valueRange, spreadsheetId, "Dywidendy!A1");
        updateRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
        await updateRequest.ExecuteAsync(cancellationToken);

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

        var batchUpdateRequest = new BatchUpdateSpreadsheetRequest { Requests = formatRequests };
        await sheetsService.Spreadsheets.BatchUpdate(batchUpdateRequest, spreadsheetId).ExecuteAsync(cancellationToken);
    }

    private static async Task WriteFeesSheetAsync(SheetsService sheetsService, string spreadsheetId, int sheetId, IReadOnlyCollection<Fee> fees, CancellationToken cancellationToken)
    {
        var values = BuildFeesRows(fees);

        var valueRange = new ValueRange { Values = values };
        var updateRequest = sheetsService.Spreadsheets.Values.Update(valueRange, spreadsheetId, "Opłaty!A1");
        updateRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
        await updateRequest.ExecuteAsync(cancellationToken);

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

        var batchUpdateRequest = new BatchUpdateSpreadsheetRequest { Requests = formatRequests };
        await sheetsService.Spreadsheets.BatchUpdate(batchUpdateRequest, spreadsheetId).ExecuteAsync(cancellationToken);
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

    private static async Task WriteLossCarryforwardSheetAsync(SheetsService sheetsService, string spreadsheetId, int sheetId, int year, IReadOnlyList<PitYearSummary> pitSummaries, CancellationToken cancellationToken)
    {
        var values = BuildLossCarryforwardRows(year, pitSummaries);

        var valueRange = new ValueRange { Values = values };
        var updateRequest = sheetsService.Spreadsheets.Values.Update(valueRange, spreadsheetId, "'Straty z lat ubiegłych'!A1");
        updateRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
        await updateRequest.ExecuteAsync(cancellationToken);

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

        var batchUpdateRequest = new BatchUpdateSpreadsheetRequest { Requests = formatRequests };
        await sheetsService.Spreadsheets.BatchUpdate(batchUpdateRequest, spreadsheetId).ExecuteAsync(cancellationToken);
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

    private static string EscapeForQuery(string value) => value.Replace("'", "\\'");

    private static async Task WritePit38SheetAsync(SheetsService sheetsService, string spreadsheetId, int sheetId, int year, int salesSumRow, int dividendsSumRow, int feesSumRow, int lossSumRow, CancellationToken cancellationToken)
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

        var valueRange = new ValueRange { Values = values };
        var updateRequest = sheetsService.Spreadsheets.Values.Update(valueRange, spreadsheetId, "'Rozliczenie PIT-38'!A1");
        updateRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
        await updateRequest.ExecuteAsync(cancellationToken);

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

        var batchUpdateRequest = new BatchUpdateSpreadsheetRequest { Requests = formatRequests };
        await sheetsService.Spreadsheets.BatchUpdate(batchUpdateRequest, spreadsheetId).ExecuteAsync(cancellationToken);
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
