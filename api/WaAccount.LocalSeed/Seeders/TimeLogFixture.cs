using System.Globalization;
using System.Text.Json;
using WaAccount.Common.ExternalServices;
using static WaAccount.Invoices.Domain.TimeLogLayout;

namespace WaAccount.LocalSeed.Seeders;

/// <summary>
/// Writes the Invoices time log for the fake Sheets service (<c>fixtures/sheets/&lt;spreadsheetId&gt;.json</c>, tab title → rows from A1).
/// Filled: every month up to the previous one is complete; the current month misses its last business day, so it stays incomplete.
/// </summary>
public static class TimeLogFixture
{
    private const string HourlyRate = "150";
    private const int ManagementHoursPerDay = 1;
    private const int CodingHoursPerDay = 7;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static async Task<string> WriteAsync(LocalDirectory localDirectory, string spreadsheetId, DateOnly today, bool filled, CancellationToken cancellationToken)
    {
        var previousMonth = today.AddMonths(-1);
        var tabs = new SortedDictionary<string, List<List<string?>>>(StringComparer.Ordinal);
        foreach (var year in new[] { previousMonth.Year, today.Year }.Distinct())
        {
            var rows = new List<List<string?>>();
            if (filled)
            {
                var lastMonth = year == today.Year ? today.Month : 12;
                for (var month = 1; month <= lastMonth; month++)
                {
                    var isCurrentMonth = year == today.Year && month == today.Month;
                    FillMonth(rows, year, month, isCurrentMonth ? today : null);
                }
            }

            tabs[SheetName(year)] = rows;
        }

        var folder = Path.Combine(localDirectory.Fixtures, "sheets");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{LocalDirectory.SafeSegment(spreadsheetId)}.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(tabs, JsonOptions), cancellationToken);
        return path;
    }

    private static void FillMonth(List<List<string?>> rows, int year, int month, DateOnly? today)
    {
        var businessDays = Enumerable.Range(1, DateTime.DaysInMonth(year, month))
            .Select(day => new DateOnly(year, month, day))
            .Where(date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            .ToList();

        var loggedDays = today is null ? businessDays : businessDays.Where(date => date < today.Value).Take(businessDays.Count - 1).ToList();

        var dayColumn = ColumnIndex(DailyHoursStartColumn);
        var managementRow = MonthRowNumber(month, ManagementHoursRowOffset) - 1;
        var codingRow = MonthRowNumber(month, CodingHoursRowOffset) - 1;
        foreach (var date in loggedDays)
        {
            SetCell(rows, managementRow, dayColumn + date.Day - 1, ManagementHoursPerDay.ToString(CultureInfo.InvariantCulture));
            SetCell(rows, codingRow, dayColumn + date.Day - 1, CodingHoursPerDay.ToString(CultureInfo.InvariantCulture));
        }

        SetCell(rows, MonthRowNumber(month, HourlyRateRowOffset) - 1, ColumnIndex(HourlyRateColumn), HourlyRate);
        SetCell(rows, managementRow, ColumnIndex(MonthlyHoursSumColumn), (loggedDays.Count * ManagementHoursPerDay).ToString(CultureInfo.InvariantCulture));
        SetCell(rows, codingRow, ColumnIndex(MonthlyHoursSumColumn), (loggedDays.Count * CodingHoursPerDay).ToString(CultureInfo.InvariantCulture));
    }

    private static void SetCell(List<List<string?>> rows, int row, int column, string value)
    {
        while (rows.Count <= row)
        {
            rows.Add([]);
        }

        while (rows[row].Count <= column)
        {
            rows[row].Add(null);
        }

        rows[row][column] = value;
    }

    private static int ColumnIndex(string column) => column.Aggregate(0, (value, letter) => value * 26 + (letter - 'A' + 1)) - 1;
}
