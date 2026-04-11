using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Dto;
using WaAccount.Invoices.Helpers;

namespace WaAccount.Invoices.Extensions;

public static class ContractExtensions
{
    public static InvoiceData ToModel(this InvoiceDetails dto, int year, int month)
    {
        return new Domain.InvoiceData(
            InvoiceNumber: $"1/{month}/{year}",
            InvoiceDate: StringFormatHelpers.InvoiceDate(year, month),
            SaleDate: StringFormatHelpers.InvoiceDate(year, month),
            PaymentDueBy: StringFormatHelpers.PaymentDate(year, month),
            Coding: new Domain.Amount(dto.BaseAmountNet * (1 - dto.ManagementPercentage)), 
            Management: new Domain.Amount(dto.BaseAmountNet * dto.ManagementPercentage),
            AdditionalServices: dto.AdditionalServicesNet.HasValue ? new Domain.Amount(dto.AdditionalServicesNet.Value) : null,
            PurchaseNumber: dto.PurchaseNumber);
    }
}
