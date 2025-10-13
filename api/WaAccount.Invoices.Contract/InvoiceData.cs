namespace WaAccount.Invoices.Contract
{
    public record InvoiceData(
        int Month,
        int Year,
        float BaseAmmountNet,
        float ManagementPercentage,
        string PurchaseNumber);
}
