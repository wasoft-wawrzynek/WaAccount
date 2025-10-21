namespace WaAccount.Invoices.Models;

public record InvoiceData(
    string InvoiceNumber, 
    DateTime InvoiceDate, 
    DateTime SaleDate, 
    DateTime PaymentDueBy, 
    Amount Management,
    Amount Coding, 
    Amount? AdditionalServices,
    string PurchaseNumber)
{
    public Amount Total => Management + Coding + (AdditionalServices ?? new Amount(0));

    public string FileName => $"Faktura_{InvoiceNumber.Replace("/", "_")}.pdf";
}

