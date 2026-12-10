namespace WaAccount.Invoices.Dto;

public class ProcessInvoiceRequest
{
    public int? Year { get; set; }
    public int? Month { get; set; }
    public DateTime? InvoiceDate { get; set; }
    public DateTime? SaleDate { get; set; }
}
