using WaAccount.Invoices.Models;

namespace WaAccount.Invoices.Services.Email;

public interface IEmailService
{
    Task<bool> SendInvoiceEmailAsync(string recipientEmail, string recipientName, InvoiceData invoiceData, byte[] invoicePdf);
    
    Task<bool> SendInvoiceReminderEmailAsync(string recipientEmail, string recipientName, int year, int month);
}