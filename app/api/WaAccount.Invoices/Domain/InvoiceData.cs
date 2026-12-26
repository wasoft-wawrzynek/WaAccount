using WaAccount.Invoices.Extensions;

namespace WaAccount.Invoices.Domain;

public record InvoiceData(
    string InvoiceNumber, 
    DateTime InvoiceDate, 
    DateTime SaleDate, 
    DateTime PaymentDueBy, 
    Amount HourlyRate,
    double ManagementHours,
    double CodingHours,
    Amount? AdditionalServices,
    string PurchaseNumber)
{
    public Amount Management => HourlyRate * ManagementHours;
    public Amount Coding => HourlyRate * CodingHours;
    public Amount Total => Management + Coding + (AdditionalServices ?? new Amount(0));

    public string FileName => InvoiceExtensions.BuildFileName(InvoiceNumber);
}
