namespace WaAccount.Invoices.Extensions;

public static class ContractExtensions
{
    public static Models.InvoiceData ToModel(this Contract.InvoiceData dto)
    {
        return new Models.InvoiceData(
            InvoiceNumber: $"1/{dto.Month}/{dto.Year}",
            InvoiceDate: InvoiceDate(dto.Year, dto.Month),
            SaleDate: InvoiceDate(dto.Year, dto.Month),
            PaymentDueBy: PaymentDate(dto.Year, dto.Month),
            Total: new Models.Amount(dto.BaseAmountNet), 
            Coding: new Models.Amount(dto.BaseAmountNet * (1 - dto.ManagementPercentage)), 
            Management: new Models.Amount(dto.BaseAmountNet * dto.ManagementPercentage), 
            PurchaseNumber: dto.PurchaseNumber);
    }

    private static DateTime InvoiceDate(int year, int month) => new DateTime(year, month, 1).AddDays(-1);

    private static DateTime PaymentDate(int year, int month) => new DateTime(year, month, 14);
}