namespace WaAccount.Invoices.Contract
{
    public record InvoiceData(
        int Month,
        int Year,
        float BaseAmountNet,
        float ManagementPercentage,
        string PurchaseNumber);
}
