using System.Globalization;
using System.Text.Json;
using WaAccount.Common.ExternalServices;
using WaAccount.Invoices.Domain;

namespace WaAccount.Invoices.Services.Email;

/// <summary>
/// Writes emails to <c>.local/outbox/mail/</c> instead of sending them through Resend; the invoice PDF is saved next to its message.
/// </summary>
public class FakeEmailService(LocalDirectory localDirectory, TimeProvider timeProvider) : IEmailService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public async Task<bool> SendInvoiceEmailAsync(string recipientEmail, string recipientName, InvoiceData invoiceData, byte[] invoicePdf)
    {
        var baseName = $"{Timestamp()}-invoice-{LocalDirectory.SafeSegment(invoiceData.InvoiceNumber)}";
        var month = invoiceData.InvoiceDate.ToString("MMMM", CultureInfo.InvariantCulture);
        var message = new { kind = "invoice", to = new { email = recipientEmail, name = recipientName }, subject = $"KRK B2B Payment - {month}", variables = new { month }, attachment = invoiceData.FileName };

        var folder = MailFolder();
        await File.WriteAllTextAsync(Path.Combine(folder, $"{baseName}.json"), JsonSerializer.Serialize(message, JsonOptions));
        await File.WriteAllBytesAsync(Path.Combine(folder, $"{baseName}.pdf"), invoicePdf);
        return true;
    }

    public async Task<bool> SendInvoiceReminderEmailAsync(string recipientEmail, string recipientName, int year, int month)
    {
        var monthName = new DateTime(year, month, 1).ToString("MMMM", CultureInfo.InvariantCulture);
        var message = new { kind = "reminder", to = new { email = recipientEmail, name = recipientName }, subject = $"Time log for {monthName} needs completing", variables = new { month = monthName } };

        await File.WriteAllTextAsync(Path.Combine(MailFolder(), $"{Timestamp()}-reminder-{year}-{month:D2}.json"), JsonSerializer.Serialize(message, JsonOptions));
        return true;
    }

    private string MailFolder() => Directory.CreateDirectory(Path.Combine(localDirectory.Outbox, "mail")).FullName;

    private string Timestamp() => timeProvider.GetUtcNow().ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
}
