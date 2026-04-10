using WaAccount.Invoices.Dto;
using WaAccount.Invoices.Helpers;

namespace WaAccount.Invoices.Extensions;

public static class ContractExtensions
{
    public static Models.InvoiceData ToModel(this InvoiceDetails dto, int year, int month)
    {
        return new Models.InvoiceData(
            InvoiceNumber: $"1/{month}/{year}",
            InvoiceDate: StringFormatHelpers.InvoiceDate(year, month),
            SaleDate: StringFormatHelpers.InvoiceDate(year, month),
            PaymentDueBy: StringFormatHelpers.PaymentDate(year, month),
            Coding: new Models.Amount(dto.BaseAmountNet * (1 - dto.ManagementPercentage)), 
            Management: new Models.Amount(dto.BaseAmountNet * dto.ManagementPercentage),
            AdditionalServices: dto.AdditionalServicesNet.HasValue ? new Models.Amount(dto.AdditionalServicesNet.Value) : null,
            PurchaseNumber: dto.PurchaseNumber);
    }
}
