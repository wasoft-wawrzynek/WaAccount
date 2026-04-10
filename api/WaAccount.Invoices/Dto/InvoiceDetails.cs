namespace WaAccount.Invoices.Dto;

public record InvoiceDetails(
    float BaseAmountNet,
    float? AdditionalServicesNet,
    float ManagementPercentage,
    string PurchaseNumber);
