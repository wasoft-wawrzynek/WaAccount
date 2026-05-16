namespace WaAccount.Invoices.Extensions;

public static class InvoiceExtensions
{
    public static string BuildInvoiceNumber(int year, int month) => $"1/{month:D2}/{year}";

    public static string BuildFileName(string invoiceNumber) => $"Faktura_{invoiceNumber.Replace("/", "_")}.pdf";

    public static string BuildFileName(int year, int month) => BuildFileName(BuildInvoiceNumber(year, month));
}
