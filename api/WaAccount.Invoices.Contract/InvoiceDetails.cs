namespace WaAccount.Invoices.Contract;

public record InvoiceDetails(
    float BaseAmountNet,
    float? AdditionalServicesNet,
    float ManagementPercentage,
    string PurchaseNumber);
