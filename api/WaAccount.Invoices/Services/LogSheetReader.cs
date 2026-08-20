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
        var hourlyRate = await ReadHourlyRate(year, month);
        var managementHours = await ReadManagementHours(year, month);
        var codingHours = await ReadCodingHours(year, month);
        return hourlyRate.HasValue && hourlyRate > 0 && managementHours.HasValue && managementHours > 0 && codingHours.HasValue && codingHours > 0;
    }

    public async Task<InvoiceData> GetInvoiceDataAsync(int year, int month, string purchaseNumber, DateTime? invoiceDate = null, DateTime? saleDate = null)
    {
        var hourlyRate = await ReadHourlyRate(year, month);
        var additionalServices = await ReadAdditionalServices(year, month);
        var managementHours = await ReadManagementHours(year, month);
        var codingHours = await ReadCodingHours(year, month);

        // TODO: Extend validation and stop processing, if Google Sheet data is not ready

        if (hourlyRate is null || managementHours is null || codingHours is null)
        {
            throw new InvalidOperationException("Time log sheet is not ready. Please, fill in hourly rate and hours.");
        }

        return new InvoiceData(
            InvoiceNumber: $"1/{month:D2}/{year}",
            InvoiceDate: invoiceDate ?? StringFormatHelpers.InvoiceDate(year, month),
            SaleDate: saleDate ?? StringFormatHelpers.InvoiceDate(year, month),
            PaymentDueBy: StringFormatHelpers.PaymentDate(year, month),
            HourlyRate: new Amount(hourlyRate.Value),
            ManagementHours: managementHours.Value,
            CodingHours: codingHours.Value,
            AdditionalServices: additionalServices,
            PurchaseNumber: purchaseNumber
        );
    }

    private async Task<double?> ReadCodingHours(int year, int month) => await ReadNumber($"{year}!AG{4 + 7 * (month - 1)}");

    private async Task<double?> ReadManagementHours(int year, int month) => await ReadNumber($"{year}!AG{3 + 7 * (month - 1)}");

    private async Task<double?> ReadHourlyRate(int year, int month)
    {
        var amount = await ReadAmount($"{year}!V{1 + 7 * (month - 1)}");
        return amount?.Net;
    }

    private async Task<Amount?> ReadAdditionalServices(int year, int month) => await ReadAmount($"{year}!AB{1 + 7 * (month - 1)}");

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