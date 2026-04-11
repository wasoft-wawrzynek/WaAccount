using MediatR;
using WaAccount.Invoices.Dto;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Services;

namespace WaAccount.Invoices.Queries;

public record DownloadInvoiceQuery(int Year, int Month, InvoiceDetails Invoice) : IRequest<DownloadInvoiceResult>;

public record DownloadInvoiceResult(byte[] PdfBytes, string FileName);

public class DownloadInvoiceQueryHandler(IFileGenerator fileGenerator) : IRequestHandler<DownloadInvoiceQuery, DownloadInvoiceResult>
{
    public async Task<DownloadInvoiceResult> Handle(DownloadInvoiceQuery query, CancellationToken cancellationToken)
    {
        if (query.Year <= 0) throw new InvalidOperationException("Missing required field: year");
        if (query.Month is <= 0 or > 12) throw new InvalidOperationException("Missing required field: month");
        ArgumentNullException.ThrowIfNull(query.Invoice, "invoice");

        var invoiceModel = query.Invoice.ToModel(query.Year, query.Month);
        var pdfBytes = await fileGenerator.GenerateInvoicePdfAsync(invoiceModel);

        return new DownloadInvoiceResult(pdfBytes, invoiceModel.FileName);
    }
}
