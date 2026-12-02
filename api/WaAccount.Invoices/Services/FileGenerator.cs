using Microsoft.Extensions.Logging;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using System.Text.RegularExpressions;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Helpers;

namespace WaAccount.Invoices.Services;

public interface IFileGenerator
{
    /// <summary>
    /// Renders the invoice PDF from the SVG template filled with the invoice data.
    /// </summary>
    Task<byte[]> GenerateInvoicePdfAsync(InvoiceData invoiceData);
}

public class FileGenerator(ILogger<FileGenerator> logger) : IFileGenerator
{
    public async Task<byte[]> GenerateInvoicePdfAsync(InvoiceData invoiceData)
    {
        var templatePath = Path.Combine(AppContext.BaseDirectory, "Resources", "Invoice_template.svg");
        var content = await File.ReadAllTextAsync(templatePath);

        content = ReplacePlaceholders(content, invoiceData);

        logger.LogInformation("Generating PDF for invoice {InvoiceNumber}. Template path: {TemplatePath}",
            invoiceData.InvoiceNumber, templatePath);

        return ConvertSvgToPdf(content);
    }

    internal string ReplacePlaceholders(string content, InvoiceData invoiceData)
    {
        var totalInWords = AmountInWordsHelper.ToPolishZlotyInWords(invoiceData.Total.Gross);
        var (totalInWordsLine1, totalInWordsLine2) = SplitInWords(totalInWords);

        var replacements = new Dictionary<string, string>
        {
            { "purchase_number", invoiceData.PurchaseNumber },
            { "hourly_rate", invoiceData.HourlyRate.Net.ToAmountString() },
            { "coding_hours", invoiceData.CodingHours.ToString("0.##") },
            { "management_hours", invoiceData.ManagementHours.ToString("0.##") },
            { "coding_brutto", invoiceData.Coding.Gross.ToAmountString() },
            { "coding_netto", invoiceData.Coding.Net.ToAmountString() },
            { "management_brutto", invoiceData.Management.Gross.ToAmountString() },
            { "management_netto", invoiceData.Management.Net.ToAmountString() },
            { "total_brutto", invoiceData.Total.Gross.ToAmountString() },
            { "total_netto", invoiceData.Total.Net.ToAmountString() },
            { "total_vat", invoiceData.Total.Vat.ToAmountString() },
            { "payment_date", invoiceData.PaymentDueBy.ToDateString() },
            { "invoice_date", invoiceData.InvoiceDate.ToDateString() },
            { "sale_date", invoiceData.SaleDate.ToDateString() },
            { "invoice_number", invoiceData.InvoiceNumber },
            { "total_in_words_line1", totalInWordsLine1 },
            { "total_in_words_line2", totalInWordsLine2 },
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

    private static (string FirstLine, string SecondLine) SplitInWords(string text, int firstLineLimit = 30)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return (string.Empty, string.Empty);
        }

        var normalized = Regex.Replace(text.Trim(), @"\s+", " ");
        if (normalized.Length <= firstLineLimit)
        {
            return (normalized, string.Empty);
        }

        var splitIndex = normalized.LastIndexOf(' ', firstLineLimit);
        if (splitIndex <= 0)
        {
            return (normalized, string.Empty);
        }

        return (
            normalized[..splitIndex].TrimEnd(),
            normalized[(splitIndex + 1)..].TrimStart());
    }

    private byte[] ConvertSvgToPdf(string svgContent)
    {
        try
        {
            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Content().Svg(svgContent);
                });
            }).GeneratePdf();

            logger.LogInformation("PDF generated successfully. Size: {Size} bytes", pdfBytes.Length);

            return pdfBytes;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating PDF from SVG content.");
            throw;
        }
    }
}