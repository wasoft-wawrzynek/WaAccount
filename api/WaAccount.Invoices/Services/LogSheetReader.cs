using Microsoft.Extensions.Options;
using WaAccount.Common.Google;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Helpers;

namespace WaAccount.Invoices.Services;

public interface IInvoiceDataProvider
{
    /// <summary>
    /// Returns whether the month's time log is complete enough to issue the invoice.
    /// </summary>
    Task<bool> IsTimeLogReady(int year, int month);

    /// <summary>
    /// Returns the time log completion for the month, including missing business days.
    /// </summary>
    Task<TimeLogReadiness> GetTimeLogReadiness(int year, int month);

    /// <summary>
    /// Builds the invoice data from the month's time log. Throws when the time log is not ready.
    /// </summary>
    Task<InvoiceData> GetInvoiceDataAsync(int year, int month, string purchaseNumber, DateTime? invoiceDate = null, DateTime? saleDate = null);
}

public class LogSheetReader(IGoogleSheetService sheetService, IOptions<InvoicesOptions> options) : IInvoiceDataProvider
{
    private const int MonthSectionHeight = 7;
    private const int HourlyRateRowOffset = 1;
    private const int AdditionalServicesRowOffset = 1;
    private const int ManagementHoursRowOffset = 3;
    private const int CodingHoursRowOffset = 4;

    private const string HourlyRateColumn = "V";
    private const string AdditionalServicesColumn = "AB";
    private const string MonthlyHoursSumColumn = "AG";
    private const string DailyHoursStartColumn = "B";
    private const string DailyHoursEndColumn = "AF";

    private const string TimeLogNotReadyMessage = "Time log sheet is not ready. Please, set hourly rate and complete management and programming entries for each business day.";

    private readonly string _spreadsheetId = string.IsNullOrEmpty(options.Value.SpreadsheetId) ? throw new InvalidOperationException("SpreadsheetId is required in Invoices configuration.") : options.Value.SpreadsheetId;

    public async Task<bool> IsTimeLogReady(int year, int month)
    {
        var readiness = await GetTimeLogReadiness(year, month);
        return readiness.IsReady;
    }

    public async Task<TimeLogReadiness> GetTimeLogReadiness(int year, int month) => await ReadTimeLogReadiness(year, month);

    public async Task<InvoiceData> GetInvoiceDataAsync(int year, int month, string purchaseNumber, DateTime? invoiceDate = null, DateTime? saleDate = null)
    {
        var readiness = await GetTimeLogReadiness(year, month);
        if (!readiness.IsReady)
        {
            throw new InvalidOperationException(TimeLogNotReadyMessage);
        }

        var additionalServices = await ReadAdditionalServices(year, month);

        return new InvoiceData(
            InvoiceNumber: $"1/{month:D2}/{year}",
            InvoiceDate: invoiceDate ?? StringFormatHelpers.InvoiceDate(year, month),
            SaleDate: saleDate ?? StringFormatHelpers.InvoiceDate(year, month),
            PaymentDueBy: StringFormatHelpers.PaymentDate(year, month),
            HourlyRate: new Amount(readiness.HourlyRate!.Value),
            ManagementHours: readiness.ManagementHours!.Value,
            CodingHours: readiness.CodingHours!.Value,
            AdditionalServices: additionalServices,
            PurchaseNumber: purchaseNumber
        );
    }

    private async Task<TimeLogReadiness> ReadTimeLogReadiness(int year, int month)
    {
        var hourlyRate = await ReadHourlyRate(year, month);
        var managementHours = await ReadManagementHours(year, month);
        var codingHours = await ReadCodingHours(year, month);

        var completion = await ReadBusinessDayCompletion(year, month);

        return new TimeLogReadiness(
            HourlyRate: hourlyRate,
            ManagementHours: managementHours,
            CodingHours: codingHours,
            BusinessDaysTotal: completion.Total,
            BusinessDaysCompleted: completion.Completed,
            MissingBusinessDates: completion.MissingDates);
    }

    private async Task<BusinessDayCompletion> ReadBusinessDayCompletion(int year, int month)
    {
        var businessDays = GetBusinessDays(year, month);
        var managementHoursRow = GetMonthRowNumber(month, ManagementHoursRowOffset);
        var codingHoursRow = GetMonthRowNumber(month, CodingHoursRowOffset);
        var range = $"{DailyHoursStartColumn}{managementHoursRow}:{DailyHoursEndColumn}{codingHoursRow}";

        var rows = await sheetService.GetRangeValuesAsync(_spreadsheetId, $"{year}", range);
        if (rows is null || rows.Count < 2)
        {
            return new BusinessDayCompletion(businessDays.Count, 0, businessDays);
        }

        var managementDayValues = rows[0];
        var codingDayValues = rows[1];
        var missingDates = new List<DateOnly>();
        var completed = 0;

        foreach (var businessDay in businessDays)
        {
            var dayIndex = businessDay.Day - 1;
            if (HasNumberAtIndex(managementDayValues, dayIndex) && HasNumberAtIndex(codingDayValues, dayIndex))
            {
                completed++;
                continue;
            }

            missingDates.Add(businessDay);
        }

        return new BusinessDayCompletion(businessDays.Count, completed, missingDates);
    }

    private static bool HasNumberAtIndex(IList<object> rowValues, int index)
    {
        if (rowValues.Count <= index)
        {
            return false;
        }

        return StringFormatHelpers.TryParseNumber(rowValues[index]?.ToString(), out _);
    }

    private static List<DateOnly> GetBusinessDays(int year, int month)
    {
        var daysInMonth = DateTime.DaysInMonth(year, month);
        var businessDays = new List<DateOnly>();

        for (var day = 1; day <= daysInMonth; day++)
        {
            var date = new DateTime(year, month, day);
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            businessDays.Add(DateOnly.FromDateTime(date));
        }

        return businessDays;
    }

    private static int GetMonthRowNumber(int month, int rowOffset) => rowOffset + MonthSectionHeight * (month - 1);

    private async Task<double?> ReadCodingHours(int year, int month) => await ReadNumber($"{year}!{MonthlyHoursSumColumn}{GetMonthRowNumber(month, CodingHoursRowOffset)}");

    private async Task<double?> ReadManagementHours(int year, int month) => await ReadNumber($"{year}!{MonthlyHoursSumColumn}{GetMonthRowNumber(month, ManagementHoursRowOffset)}");

    private async Task<double?> ReadHourlyRate(int year, int month)
    {
        var amount = await ReadAmount($"{year}!{HourlyRateColumn}{GetMonthRowNumber(month, HourlyRateRowOffset)}");
        return amount?.Net;
    }

    private async Task<Amount?> ReadAdditionalServices(int year, int month) => await ReadAmount($"{year}!{AdditionalServicesColumn}{GetMonthRowNumber(month, AdditionalServicesRowOffset)}");

    private async Task<Amount?> ReadAmount(string cellCoordinates)
    {
        var cellString = await sheetService.GetCellValueByA1NotationAsync(_spreadsheetId, cellCoordinates);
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
        var cellString = await sheetService.GetCellValueByA1NotationAsync(_spreadsheetId, cellCoordinates);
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

    private sealed record BusinessDayCompletion(int Total, int Completed, IReadOnlyList<DateOnly> MissingDates);
}