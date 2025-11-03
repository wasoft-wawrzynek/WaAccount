namespace WaAccount.Invoices.Contract;

public record InvoiceDetails(
    int Month,
    int Year,
    float BaseAmountNet,
    float? AdditionalServicesNet,
    float ManagementPercentage,
    string PurchaseNumber);
