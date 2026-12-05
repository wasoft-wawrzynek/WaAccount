using FluentAssertions;
using Microsoft.Extensions.Options;
using NSubstitute;
using WaAccount.Common.Google;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Services;

namespace WaAccount.Invoices.Tests.Unit;

public class LogSheetReaderTests
{
    private const int Year = 2026;
    private const int Month = 11;
    private const string PurchaseNumber = "PO-2026-001";
    private const string SpreadsheetId = "test-spreadsheet-id";

    private static readonly int MonthOffset = 7 * (Month - 1);
    private static readonly string HourlyRateCell = $"{Year}!V{1 + MonthOffset}";
    private static readonly string ManagementHoursCell = $"{Year}!AG{3 + MonthOffset}";
    private static readonly string CodingHoursCell = $"{Year}!AG{4 + MonthOffset}";
    private static readonly string DailyHoursRange = $"B{3 + MonthOffset}:AF{4 + MonthOffset}";
    private static readonly string SheetName = $"{Year}";

    private readonly IGoogleSheetService _sheetService = Substitute.For<IGoogleSheetService>();
    private readonly LogSheetReader _reader;

    public LogSheetReaderTests()
    {
        var options = Options.Create(new InvoicesOptions
        {
            SpreadsheetId = SpreadsheetId,
            BaseFolderId = "test-folder-id",
            PurchaseNumber = PurchaseNumber,
            RecipientEmail = "recipient@example.com",
            RecipientName = "Recipient",
            Resend = new ResendSettings { ApiKey = "test-key", InvoiceTemplateId = Guid.NewGuid(), ReminderTemplateId = Guid.NewGuid(), FromEmail = "sender@example.com", FromName = "Sender" }
        });

        _reader = new LogSheetReader(_sheetService, options);
    }

    [Fact]
    public async Task IsTimeLogReady_WhenBusinessDaysArePartiallyFilled_ReturnsFalse()
    {
        SetupMonthlySummaryCells(hourlyRate: "192,92 zł", managementHours: "23,0", codingHours: "17,0");

        var managementDailyHours = new List<object> { "0", "0", "0", "0", "0", "4,0", "5,0", "1,0", "8,0", "5,0" };
        var codingDailyHours = new List<object> { "0", "0", "0", "0", "0", "4,0", "3,0", "7,0", "0", "3,0" };
        SetupDailyHoursRows(managementDailyHours, codingDailyHours);

        var result = await _reader.IsTimeLogReady(Year, Month);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsTimeLogReady_WhenAllBusinessDaysContainZero_ReturnsTrue()
    {
        SetupMonthlySummaryCells(hourlyRate: "192,92 zł", managementHours: "0", codingHours: "0");

        var managementDailyHours = BuildDailyHoursRow("0");
        var codingDailyHours = BuildDailyHoursRow("0");
        SetupDailyHoursRows(managementDailyHours, codingDailyHours);

        var result = await _reader.IsTimeLogReady(Year, Month);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsTimeLogReady_WhenOneBusinessDayIsMissingInOneRow_ReturnsFalse()
    {
        SetupMonthlySummaryCells(hourlyRate: "192,92 zł", managementHours: "23,0", codingHours: "17,0");

        var managementDailyHours = BuildDailyHoursRow("1,0");
        var codingDailyHours = BuildDailyHoursRow("1,0");
        codingDailyHours[GetFirstBusinessDayIndex()] = string.Empty;
        SetupDailyHoursRows(managementDailyHours, codingDailyHours);

        var result = await _reader.IsTimeLogReady(Year, Month);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsTimeLogReady_WhenBusinessDayContainsNonNumericValue_ReturnsFalse()
    {
        SetupMonthlySummaryCells(hourlyRate: "192,92 zł", managementHours: "23,0", codingHours: "17,0");

        var managementDailyHours = BuildDailyHoursRow("1,0");
        var codingDailyHours = BuildDailyHoursRow("1,0");
        managementDailyHours[GetFirstBusinessDayIndex()] = "abc";
        SetupDailyHoursRows(managementDailyHours, codingDailyHours);

        var result = await _reader.IsTimeLogReady(Year, Month);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsTimeLogReady_WhenHourlyRateIsZero_ReturnsFalse()
    {
        SetupMonthlySummaryCells(hourlyRate: "0,00 zł", managementHours: "23,0", codingHours: "17,0");

        var result = await _reader.IsTimeLogReady(Year, Month);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetTimeLogReadiness_WhenSomeBusinessDaysAreMissing_ReturnsMissingDatesAndProgress()
    {
        SetupMonthlySummaryCells(hourlyRate: "192,92 zł", managementHours: "23,0", codingHours: "17,0");

        var managementDailyHours = BuildDailyHoursRow("1,0");
        var codingDailyHours = BuildDailyHoursRow("1,0");

        var firstMissingDayIndex = GetNthBusinessDayIndex(2);
        var secondMissingDayIndex = GetNthBusinessDayIndex(4);

        managementDailyHours[firstMissingDayIndex] = string.Empty;
        codingDailyHours[secondMissingDayIndex] = string.Empty;

        SetupDailyHoursRows(managementDailyHours, codingDailyHours);

        var readiness = await _reader.GetTimeLogReadiness(Year, Month);

        readiness.IsReady.Should().BeFalse();
        readiness.BusinessDaysTotal.Should().BeGreaterThan(0);
        readiness.BusinessDaysCompleted.Should().Be(readiness.BusinessDaysTotal - 2);
        readiness.MissingBusinessDates.Should().Equal(
            new DateOnly(Year, Month, firstMissingDayIndex + 1),
            new DateOnly(Year, Month, secondMissingDayIndex + 1));
    }

    [Fact]
    public async Task GetTimeLogReadiness_WhenAllBusinessDaysAreFilled_ReturnsNoMissingDates()
    {
        SetupMonthlySummaryCells(hourlyRate: "192,92 zł", managementHours: "0", codingHours: "0");

        var managementDailyHours = BuildDailyHoursRow("0");
        var codingDailyHours = BuildDailyHoursRow("0");
        SetupDailyHoursRows(managementDailyHours, codingDailyHours);

        var readiness = await _reader.GetTimeLogReadiness(Year, Month);

        readiness.IsReady.Should().BeTrue();
        readiness.MissingBusinessDates.Should().BeEmpty();
        readiness.BusinessDaysCompleted.Should().Be(readiness.BusinessDaysTotal);
    }

    [Fact]
    public async Task GetInvoiceDataAsync_WhenTimeLogIsNotReady_ThrowsInvalidOperationException()
    {
        SetupMonthlySummaryCells(hourlyRate: "192,92 zł", managementHours: "23,0", codingHours: "17,0");

        var managementDailyHours = new List<object> { "0", "0", "0", "0", "0", "4,0", "5,0", "1,0", "8,0", "5,0" };
        var codingDailyHours = new List<object> { "0", "0", "0", "0", "0", "4,0", "3,0", "7,0", "0", "3,0" };
        SetupDailyHoursRows(managementDailyHours, codingDailyHours);

        Func<Task> act = async () => await _reader.GetInvoiceDataAsync(Year, Month, PurchaseNumber);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Time log sheet is not ready*");
    }

    private void SetupMonthlySummaryCells(string hourlyRate, string managementHours, string codingHours)
    {
        _sheetService.GetCellValueByA1NotationAsync(SpreadsheetId, HourlyRateCell).Returns(hourlyRate);
        _sheetService.GetCellValueByA1NotationAsync(SpreadsheetId, ManagementHoursCell).Returns(managementHours);
        _sheetService.GetCellValueByA1NotationAsync(SpreadsheetId, CodingHoursCell).Returns(codingHours);
    }

    private void SetupDailyHoursRows(IList<object> managementDailyHours, IList<object> codingDailyHours)
    {
        _sheetService.GetRangeValuesAsync(SpreadsheetId, SheetName, DailyHoursRange)
            .Returns(new List<IList<object>> { managementDailyHours, codingDailyHours });
    }

    private static List<object> BuildDailyHoursRow(string weekdayValue)
    {
        var daysInMonth = DateTime.DaysInMonth(Year, Month);
        var values = new List<object>(daysInMonth);

        for (var day = 1; day <= daysInMonth; day++)
        {
            var date = new DateTime(Year, Month, day);
            values.Add(date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? string.Empty : weekdayValue);
        }

        return values;
    }

    private static int GetFirstBusinessDayIndex()
    {
        var daysInMonth = DateTime.DaysInMonth(Year, Month);
        for (var day = 1; day <= daysInMonth; day++)
        {
            var date = new DateTime(Year, Month, day);
            if (date.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            {
                return day - 1;
            }
        }

        throw new InvalidOperationException("No business day found for the selected month.");
    }

    private static int GetNthBusinessDayIndex(int businessDayOrdinal)
    {
        if (businessDayOrdinal <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(businessDayOrdinal));
        }

        var daysInMonth = DateTime.DaysInMonth(Year, Month);
        var currentBusinessDay = 0;

        for (var day = 1; day <= daysInMonth; day++)
        {
            var date = new DateTime(Year, Month, day);
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            currentBusinessDay++;
            if (currentBusinessDay == businessDayOrdinal)
            {
                return day - 1;
            }
        }

        throw new InvalidOperationException("Business day ordinal is outside selected month.");
    }
}