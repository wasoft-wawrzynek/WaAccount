using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Helpers;
using WaAccount.Invoices.Services.Google.Sheet;

namespace WaAccount.Invoices.Services;

public interface IInvoiceDataProvider
{
    Task<bool> IsTimeLogReady(int year, int month);
    Task<InvoiceData> GetInvoiceDataAsync(int year, int month, string purchaseNumber, DateTime? invoiceDate = null, DateTime? saleDate = null);
}

public class LogSheetReader(IGoogleSheetService sheetService) : IInvoiceDataProvider
{
    public async Task<bool> IsTimeLogReady(int year, int month)
    {
        var managementHours = await ReadNumber($"{year}!AG{3 + 7 * (month - 1)}");
        var codingHours = await ReadNumber($"{year}!AG{4 + 7 * (month - 1)}");
        return managementHours.HasValue && managementHours > 0 && codingHours.HasValue && codingHours > 0;
    }

    public async Task<InvoiceData> GetInvoiceDataAsync(int year, int month, string purchaseNumber, DateTime? invoiceDate = null, DateTime? saleDate = null)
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
            InvoiceNumber: $"1/{month:D2}/{year}",
            InvoiceDate: invoiceDate ?? StringFormatHelpers.InvoiceDate(year, month),
            SaleDate: saleDate ?? StringFormatHelpers.InvoiceDate(year, month),
            PaymentDueBy: StringFormatHelpers.PaymentDate(year, month),
            Management: new Amount(baseAmount.Net * managementRatio.Value),
            Coding: new Amount(baseAmount.Net * (1 - managementRatio.Value)),
            AdditionalServices: additionalServices,
            PurchaseNumber: purchaseNumber
        );
    }

    private async Task<Amount?> ReadBaseAmount(int year, int month) => await ReadAmount($"{year}!V{1 + 7 * (month - 1)}");

    private async Task<Amount?> ReadAdditionalServicesCellNumber(int year, int month) => await ReadAmount($"{year}!AB{1 + 7 * (month - 1)}");

    private async Task<double?> ReadManagementRatio(int year, int month)
    {
        var cellCoordinates = $"{year}!AH{3 + 7 * (month - 1)}";

        var managementRatioString = await sheetService.GetCellValueByA1NotationAsync(cellCoordinates);
        if (string.IsNullOrEmpty(managementRatioString))
        {
            return null;
        }

        if (!StringFormatHelpers.TryParsePercent(managementRatioString, out var codingRatio))
        {
            return null;
        }
        return codingRatio;
    }

    private async Task<Amount?> ReadAmount(string cellCoordinates)
    {
        var cellString = await sheetService.GetCellValueByA1NotationAsync(cellCoordinates);
        if (string.IsNullOrEmpty(cellString))
        {
            return null;
        }

        if (!StringFormatHelpers.TryParsePln(cellString, out var cellValue))
        {
            return null;
        }
        return cellValue;
    }

    private async Task<double?> ReadNumber(string cellCoordinates)
    {
        var cellString = await sheetService.GetCellValueByA1NotationAsync(cellCoordinates);
        if (string.IsNullOrEmpty(cellString))
        {
            return null;
        }

        if (!StringFormatHelpers.TryParseNumber(cellString, out var cellValue))
        {
            return null;
        }
        return cellValue;
    }
}