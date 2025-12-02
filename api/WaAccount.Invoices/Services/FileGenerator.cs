using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Models;
using Svg.Skia;
using SkiaSharp;

namespace WaAccount.Invoices.Services;

public interface IFileGenerator
{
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

    private byte[] ConvertSvgToPdf(string svgContent)
    {
        try
        {
            using var svg = new SKSvg();
            svg.FromSvg(svgContent);

            if (svg.Picture == null)
                throw new InvalidOperationException("Failed to parse SVG content.");

            const float pageWidth = 595f;
            const float pageHeight = 842f;

            using var outputStream = new MemoryStream();
            using (var document = SKDocument.CreatePdf(outputStream))
            {
                using var canvas = document.BeginPage(pageWidth, pageHeight);

                var pic = svg.Picture;
                var picBounds = pic.CullRect;
                var scaleX = pageWidth / picBounds.Width;
                var scaleY = pageHeight / picBounds.Height;
                var scale = Math.Min(scaleX, scaleY);

                var translateX = (pageWidth - picBounds.Width * scale) / 2f;
                var translateY = (pageHeight - picBounds.Height * scale) / 2f;

                canvas.Save();
                canvas.Translate(translateX, translateY);
                var matrix = SKMatrix.CreateScale(scale, scale);
                canvas.Concat(ref matrix);
                canvas.DrawPicture(pic);
                canvas.Restore();

                document.EndPage();
                document.Close();
            }

            var pdfBytes = outputStream.ToArray();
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
