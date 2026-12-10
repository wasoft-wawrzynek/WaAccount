using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Queries;
using WaAccount.Degiro.Services.Export;

namespace WaAccount.Degiro.Commands;

public record ExportYearSummaryCommand(string UserId, int Year) : IRequest<YearExportResult>;

public class ExportYearSummaryCommandHandler(ILogger<ExportYearSummaryCommandHandler> logger, ISender sender, IYearSummaryWriter writer) : IRequestHandler<ExportYearSummaryCommand, YearExportResult>
{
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

        logger.LogInformation("Starting Degiro year export for user {UserId}, year {Year}", request.UserId, request.Year);

        var sales = (await sender.Send(new GetSalesQuery(request.UserId), cancellationToken)).Where(sale => sale.TransactionDate.Year == request.Year).OrderBy(sale => sale.TransactionDate).ToList();
        var dividends = (await sender.Send(new GetDividendHistoryQuery(request.UserId), cancellationToken)).Where(dividend => dividend.TransactionDate.Year == request.Year).OrderBy(dividend => dividend.TransactionDate).ToList();
        var fees = (await sender.Send(new GetFeeHistoryQuery(request.UserId), cancellationToken)).Where(fee => fee.TransactionDate.Year == request.Year).OrderBy(fee => fee.TransactionDate).ToList();
        var pitSummaries = await sender.Send(new GetPitYearSummariesQuery(request.UserId), cancellationToken);

        var spreadsheetId = await writer.WriteAsync(new YearSummaryData(request.Year, pitSummaries, sales, dividends, fees), cancellationToken);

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
}
