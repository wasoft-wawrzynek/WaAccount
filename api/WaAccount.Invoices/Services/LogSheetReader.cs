using WaAccount.Invoices.Helpers;
using WaAccount.Invoices.Models;
using WaAccount.Invoices.Services.Google.Sheet;

namespace WaAccount.Invoices.Services;

public interface IInvoiceDataProvider
{
    Task<InvoiceData> GetInvoiceDataAsync(int year, int month, string purchaseNumber);
}

public class LogSheetReader(IGoogleSheetService sheetService) : IInvoiceDataProvider
{
    public async Task<InvoiceData> GetInvoiceDataAsync(int year, int month, string purchaseNumber)
    {
        var baseAmount = await ReadBaseAmount(year, month);
        var additionalServices = await ReadAdditionalServicesCellNumber(year, month);
        var managementRatio = await ReadManagementRatio(year, month);

        // TODO: Extend validation and stop processing, if Google Sheet data is not ready

        if (baseAmount is null || managementRatio is null)
        {
            throw new InvalidOperationException("Time log sheet is not ready. Please, fill in base amount, additional services and hours.");
        }

        return new InvoiceData(
            InvoiceNumber: $"1/{month}/{year}",
            InvoiceDate: StringFormatHelpers.InvoiceDate(year, month),
            SaleDate: StringFormatHelpers.InvoiceDate(year, month),
            PaymentDueBy: StringFormatHelpers.PaymentDate(year, month),
            Management: new Amount(baseAmount.Net * managementRatio.Value),
            Coding: new Amount(baseAmount.Net * (1 - managementRatio.Value)),
            AdditionalServices: additionalServices,
            PurchaseNumber: purchaseNumber
        );
    }

    private async Task<Amount?> ReadBaseAmount(int year, int month)
    {
        var cellCoordinates = $"{year}!V{1 + 7 * (month - 1)}";

        var baseAmountString = await sheetService.GetCellValueByA1NotationAsync(cellCoordinates);
        if (string.IsNullOrEmpty(baseAmountString))
        {
            return null;
        }

        if (!StringFormatHelpers.TryParsePln(baseAmountString, out var baseAmount))
        {
            return null;
        }
        return baseAmount;
    }

    private async Task<Amount?> ReadAdditionalServicesCellNumber(int year, int month)
    {
        var cellCoordinates = $"{year}!AB{1 + 7 * (month - 1)}";

        var additionalServicesString = await sheetService.GetCellValueByA1NotationAsync(cellCoordinates);
        if (string.IsNullOrEmpty(additionalServicesString))
        {
            return null;
        }

        if (!StringFormatHelpers.TryParsePln(additionalServicesString, out var additionalServices))
        {
            return null;
        }
        return additionalServices;
    }

    private async Task<double?> ReadManagementRatio(int year, int month)
    {
        var cellCoordinates = $"{year}!AH{3 + 7 * (month - 1)}";

        var managementRationString = await sheetService.GetCellValueByA1NotationAsync(cellCoordinates);
        if (string.IsNullOrEmpty(managementRationString))
        {
            return null;
        }

        if (!StringFormatHelpers.TryParsePercent(managementRationString, out var codingRatio))
        {
            return null;
        }
        return codingRatio;
    }
}