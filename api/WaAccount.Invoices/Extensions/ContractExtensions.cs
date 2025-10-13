namespace WaAccount.Invoices.Extensions;

public static class ContractExtensions
{
    public static Models.InvoiceData ToModel(this Contract.InvoiceData dto)
    {
        return new Models.InvoiceData(
            InvoiceNumber: $"1/{dto.Month}/{dto.Year}",
            InvoiceDate: new DateTime(dto.Year, dto.Month, 1).AddDays(-1), 
            SaleDate: new DateTime(dto.Year, dto.Month, 1).AddDays(-1), 
            PaymentDueBy: new DateTime(dto.Year, dto.Month, 1), 
            Total: new Models.Ammount(dto.BaseAmmountNet), 
            Coding: new Models.Ammount(dto.BaseAmmountNet * (1 - dto.ManagementPercentage)), 
            Management: new Models.Ammount(dto.BaseAmmountNet * dto.ManagementPercentage), 
            PurchaseNumber: dto.PurchaseNumber);
    }
}
