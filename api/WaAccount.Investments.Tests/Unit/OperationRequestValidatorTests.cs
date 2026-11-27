using FluentAssertions;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Validators;

namespace WaAccount.Investments.Tests.Unit;

public class OperationRequestValidatorTests
{
    [Fact]
    public void MarketValuationAdjustmentValidator_WhenCurrentAccountValueIsNegative_ReturnsError()
    {
        var request = new MarketValuationAdjustmentOperationRequest
        {
            CurrentAccountValue = -1m,
            Date = DateTime.UtcNow,
            DestinationAccountId = 1,
        };

        var result = new MarketValuationAdjustmentOperationRequestValidator().Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Select(item => item.ErrorMessage).Should().Contain("CurrentAccountValue cannot be negative.");
    }
}
