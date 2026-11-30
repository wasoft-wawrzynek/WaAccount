using FluentAssertions;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Validators;

namespace WaAccount.Investments.Tests.Unit;

public class OperationDateRulesTests
{
    private static readonly DateTime UtcNow = new(2026, 2, 28, 23, 30, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("2026-02-28")] // today
    [InlineData("2026-03-01")] // tomorrow in UTC = today for clients ahead of UTC (grace day)
    [InlineData("2020-01-01")]
    public void IsInFuture_WhenDateIsNotAfterTomorrow_ReturnsFalse(string date)
    {
        OperationDateRules.IsInFuture(DateTime.SpecifyKind(DateTime.Parse(date), DateTimeKind.Utc), UtcNow).Should().BeFalse();
    }

    [Theory]
    [InlineData("2026-03-02")]
    [InlineData("2027-01-02")]
    public void IsInFuture_WhenDateIsAfterTomorrow_ReturnsTrue(string date)
    {
        OperationDateRules.IsInFuture(DateTime.SpecifyKind(DateTime.Parse(date), DateTimeKind.Utc), UtcNow).Should().BeTrue();
    }

    [Fact]
    public void ExternalFlowValidator_WhenDateIsInFuture_ReturnsError()
    {
        var request = new ExternalFlowOperationRequest
        {
            Amount = 100m,
            Date = DateTime.UtcNow.AddYears(1),
            DestinationAccountId = 1,
        };

        var result = new ExternalFlowOperationRequestValidator().Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Select(item => item.ErrorMessage).Should().Contain("Date cannot be in the future.");
    }
}
