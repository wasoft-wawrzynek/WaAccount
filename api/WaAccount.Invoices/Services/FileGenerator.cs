using Microsoft.Extensions.Logging;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text.RegularExpressions;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Models;

namespace WaAccount.Invoices.Services;

public interface IFileGenerator
{
    Task<bool> GenerateInvoiceAsync(InvoiceData invoiceData, string outputPath);
}

public class FileGenerator(ILogger<FileGenerator> logger) : IFileGenerator
{
    public async Task<bool> GenerateInvoiceAsync(InvoiceData invoiceData, string outputPath)
    {
        var content = await File.ReadAllTextAsync("Resources\\Invoice_template.svg");

        content = ReplacePlaceholders(content, invoiceData);

        return SaveSvgAsPdfAsync(content, outputPath);
    }

    private string ReplacePlaceholders(string content, InvoiceData invoiceData)
    {
        var replacements = new Dictionary<string, string>
        {
            { "purchase_number", invoiceData.PurchaseNumber },
            { "coding_brutto", invoiceData.Coding.Gross.ToAmountString() },
            { "coding_netto", invoiceData.Coding.Net.ToAmountString() },
            { "management_brutto", invoiceData.Management.Gross.ToAmountString() },
            { "management_netto", invoiceData.Management.Net.ToAmountString() },
            { "total_brutto", invoiceData.Total.Gross.ToAmountString() },
            { "total_netto", invoiceData.Total.Net.ToAmountString() },
            { "total_vat", invoiceData.Total.Vat.ToAmountString() },
            { "payment_date", invoiceData.PaymentDueBy.ToDateString() },
            { "invoice_date", invoiceData.InvoiceDate.ToDateString() },
            { "invoice_number", invoiceData.InvoiceNumber },
        };

        var missingKeys = new List<string>();

        content = Regex.Replace(content, @"\{\{\s*(\w+)\s*\}\}", match =>
        {
            var key = match.Groups[1].Value;
            if (!replacements.TryGetValue(key, out var value))
            {
                missingKeys.Add(key);
                return match.Value;
            }

            return value;
        });

        if (missingKeys.Count > 0)
        {
            logger.LogWarning("Template contains keys not found in replacements dictionary: {MissingKeys}", string.Join(", ", missingKeys.Distinct()));
        }

        return content;
    }

    private bool SaveSvgAsPdfAsync(string svgContent, string outputPdfPath)
    {
        try
        {
            QuestPDF.Settings.License = LicenseType.Community;
            Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Content().Svg(svgContent);
                    });
                })
                .GeneratePdf(outputPdfPath);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating PDF from SVG content.");
            return false;
        }
    }
}
