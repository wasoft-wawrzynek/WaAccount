using WaAccount.Invoices.Helpers;

namespace WaAccount.Invoices.Extensions;

public static class ContractExtensions
{
    public static Models.InvoiceData ToModel(this Contract.InvoiceDetails dto)
    {
        return new Models.InvoiceData(
            InvoiceNumber: $"1/{dto.Month}/{dto.Year}",
            InvoiceDate: StringFormatHelpers.InvoiceDate(dto.Year, dto.Month),
            SaleDate: StringFormatHelpers.InvoiceDate(dto.Year, dto.Month),
            PaymentDueBy: StringFormatHelpers.PaymentDate(dto.Year, dto.Month),
            Coding: new Models.Amount(dto.BaseAmountNet * (1 - dto.ManagementPercentage)), 
            Management: new Models.Amount(dto.BaseAmountNet * dto.ManagementPercentage),
            AdditionalServices: dto.AdditionalServicesNet.HasValue ? new Models.Amount(dto.AdditionalServicesNet.Value) : null,
            PurchaseNumber: dto.PurchaseNumber);
    }
}
