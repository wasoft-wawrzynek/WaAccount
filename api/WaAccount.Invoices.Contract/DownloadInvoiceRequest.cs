namespace WaAccount.Invoices.Contract;

public class DownloadInvoiceRequest
{
    public required int Year { get; set; }
    public required int Month { get; set; }
    public required InvoiceDetails Invoice { get; set; }
}
