using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Dto;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Services.Google.Drive;

namespace WaAccount.Invoices.Queries;

public record GetInvoiceStatusQuery(int Year, int Month) : IRequest<InvoiceStatusResponse>;

public class GetInvoiceStatusQueryHandler(ILogger<GetInvoiceStatusQueryHandler> logger, IInvoiceDataProvider invoiceDataProvider, IGoogleDriveService cloudStorageService, IOptions<InvoicesOptions> options)
    : IRequestHandler<GetInvoiceStatusQuery, InvoiceStatusResponse>
{
    public async Task<InvoiceStatusResponse> Handle(GetInvoiceStatusQuery query, CancellationToken cancellationToken)
    {
        if (query.Year <= 0) throw new InvalidOperationException("Missing required field: year");
        if (query.Month <= 0) throw new InvalidOperationException("Missing required field: month");
        if (query.Month > 12) throw new InvalidOperationException("Invalid month: Month must be between 1 and 12");

        var baseFolderId = options.Value.BaseFolderId;

        var driveFileUrl = await cloudStorageService.GetInvoiceFileUrlAsync(query.Year, query.Month, baseFolderId);
        var timeLogReadiness = await invoiceDataProvider.GetTimeLogReadiness(query.Year, query.Month);
        var isTimeLogReady = timeLogReadiness.IsReady;

        var response = new InvoiceStatusResponse
        {
            Year = query.Year,
            Month = query.Month,
            IsTimeLogReady = isTimeLogReady,
            TimeLogReadiness = new TimeLogReadinessDetails
            {
                BusinessDaysTotal = timeLogReadiness.BusinessDaysTotal,
                BusinessDaysCompleted = timeLogReadiness.BusinessDaysCompleted,
                MissingDates = [.. timeLogReadiness.MissingBusinessDates.Select(date => date.ToString("yyyy-MM-dd"))]
            },
            IsAlreadyGenerated = driveFileUrl is not null,
            DriveFileUrl = driveFileUrl,
            TimeLogSheetUrl = $"https://docs.google.com/spreadsheets/d/{options.Value.SpreadsheetId}"
        };

        if (!isTimeLogReady)
        {
            return response;
        }

        try
        {
            var invoiceData = await invoiceDataProvider.GetInvoiceDataAsync(query.Year, query.Month, options.Value.PurchaseNumber);
            response.Invoice = new InvoicePreview
            {
                InvoiceNumber = invoiceData.InvoiceNumber,
                InvoiceDate = invoiceData.InvoiceDate,
                PaymentDueBy = invoiceData.PaymentDueBy,
                HourlyRate = invoiceData.HourlyRate.Net,
                ManagementHours = invoiceData.ManagementHours,
                CodingHours = invoiceData.CodingHours,
                BaseAmountNet = invoiceData.Coding.Net + invoiceData.Management.Net,
                ManagementNet = invoiceData.Management.Net,
                ManagementGross = invoiceData.Management.Gross,
                CodingNet = invoiceData.Coding.Net,
                CodingGross = invoiceData.Coding.Gross,
                AdditionalServicesNet = invoiceData.AdditionalServices?.Net,
                TotalNet = invoiceData.Total.Net,
                TotalGross = invoiceData.Total.Gross,
                PurchaseNumber = invoiceData.PurchaseNumber
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to read invoice data for {Year}/{Month}", query.Year, query.Month);
        }

        return response;
    }
}
