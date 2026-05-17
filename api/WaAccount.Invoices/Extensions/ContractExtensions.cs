using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Dto;
using WaAccount.Invoices.Helpers;

namespace WaAccount.Invoices.Extensions;

public static class ContractExtensions
{
    public static InvoiceData ToModel(this InvoiceDetails dto, int year, int month)
    {
        return new InvoiceData(
            InvoiceNumber: InvoiceExtensions.BuildInvoiceNumber(year, month),
            InvoiceDate: StringFormatHelpers.InvoiceDate(year, month),
            SaleDate: StringFormatHelpers.InvoiceDate(year, month),
            PaymentDueBy: StringFormatHelpers.PaymentDate(year, month),
            Coding: new Amount(dto.BaseAmountNet * (1 - dto.ManagementPercentage)), 
            Management: new Amount(dto.BaseAmountNet * dto.ManagementPercentage),
            AdditionalServices: dto.AdditionalServicesNet.HasValue ? new Amount(dto.AdditionalServicesNet.Value) : null,
            PurchaseNumber: dto.PurchaseNumber);
    }
}
