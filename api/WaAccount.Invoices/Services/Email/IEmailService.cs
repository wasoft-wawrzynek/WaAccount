using WaAccount.Invoices.Domain;

namespace WaAccount.Invoices.Services.Email;

public interface IEmailService
{
    /// <summary>
    /// Sends the invoice email with the PDF attached. False when sending failed (the error is logged).
    /// </summary>
    Task<bool> SendInvoiceEmailAsync(string recipientEmail, string recipientName, InvoiceData invoiceData, byte[] invoicePdf);
    
    /// <summary>
    /// Sends a reminder that the time log for the month is not complete yet. False when sending failed (the error is logged).
    /// </summary>
    Task<bool> SendInvoiceReminderEmailAsync(string recipientEmail, string recipientName, int year, int month);
}