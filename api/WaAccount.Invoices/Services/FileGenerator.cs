using WaAccount.Invoices.Models;

namespace WaAccount.Invoices.Services;

public interface IFileGenerator
{
    Task<string> GenerateInvoiceAsync(InvoiceData invoiceData);
}

public class FileGenerator : IFileGenerator
{
    public async Task<string> GenerateInvoiceAsync(InvoiceData invoiceData)
    {
        var content = await File.ReadAllTextAsync("Resources\\Invoice_template.svg");
        return content;
    }
}
