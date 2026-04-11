using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Extensions;
using WaAccount.Invoices.Commands;
using WaAccount.Invoices.Dto;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Queries;

namespace WaAccount.Invoices.Functions;

public class InvoicesFunctions(ISender sender)
{
    [Function("Invoices_GetInvoiceStatus")]
    public async Task<IActionResult> GetInvoiceStatus([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "invoices/status/{year:int}/{month:int}")] HttpRequest request, int year, int month)
    {
        var result = await sender.Send(new GetInvoiceStatusQuery(year, month));
        return new OkObjectResult(result);
    }

    [Function("Invoices_DownloadInvoice")]
    public async Task<IActionResult> DownloadInvoice([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "invoices/download")] HttpRequest request)
    {
        var input = await request.ToDto<DownloadInvoiceRequest>() ?? throw new InvalidOperationException("Request body is required.");
        var result = await sender.Send(new DownloadInvoiceQuery(input.Year, input.Month, input.Invoice));
        return new FileContentResult(result.PdfBytes, "application/pdf") { FileDownloadName = result.FileName };
    }

    [Function("Invoices_GenerateInvoice")]
    public async Task<IActionResult> GenerateInvoice([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "invoices/generate")] HttpRequest request)
    {
        var input = await request.ToDto<GenerateInvoiceRequest>() ?? throw new InvalidOperationException("Request body is required.");
        var command = new GenerateInvoiceCommand(input.Year, input.Month, input.Invoice, input.RecipientEmail, input.RecipientName, input.BaseFolderId);
        var result = await sender.Send(command);
        return result.ToActionResult();
    }

    [Function("Invoices_ProcessInvoice")]
    public async Task<IActionResult> ProcessInvoice([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "invoices/process")] HttpRequest request)
    {
        var input = await request.ToDto<ProcessInvoiceRequest>();
        var now = DateTime.UtcNow;
        var command = new ProcessInvoiceCommand(input?.Year ?? now.Year, input?.Month ?? now.Month);
        var result = await sender.Send(command);
        return result.ToActionResult();
    }
}
