namespace WaAccount.Invoices.Domain;

/// <summary>
/// Cell layout of the time-log spreadsheet: one tab per year, one 7-row section per month, one column per day of the month.
/// </summary>
public static class TimeLogLayout
{
    public const int MonthSectionHeight = 7;
    public const int HourlyRateRowOffset = 1;
    public const int AdditionalServicesRowOffset = 1;
    public const int ManagementHoursRowOffset = 3;
    public const int CodingHoursRowOffset = 4;

    public const string HourlyRateColumn = "V";
    public const string AdditionalServicesColumn = "AB";
    public const string MonthlyHoursSumColumn = "AG";
    public const string DailyHoursStartColumn = "B";
    public const string DailyHoursEndColumn = "AF";

    public static string SheetName(int year) => $"{year}";

    public static int MonthRowNumber(int month, int rowOffset) => rowOffset + MonthSectionHeight * (month - 1);
}
