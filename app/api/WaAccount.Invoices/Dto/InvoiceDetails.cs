namespace WaAccount.Invoices.Dto;

public record InvoiceDetails(
    double HourlyRate,
    double CodingHours,
    double ManagementHours,
    float? AdditionalServicesNet,
    string PurchaseNumber);
