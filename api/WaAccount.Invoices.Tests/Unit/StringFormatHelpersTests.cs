using FluentAssertions;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Helpers;

namespace WaAccount.Invoices.Tests.Unit;

public class StringFormatHelpersTests
{
    public class TryParseNumberTests
    {
        [Theory]
        [InlineData("123", 123d)]
        [InlineData("123.45", 123.45d)]
        [InlineData("123,45", 123.45d)]
        [InlineData("1 234,56", 1234.56d)]
        [InlineData("1 234.56", 1234.56d)]
        [InlineData("1.234,56", 1234.56d)]
        [InlineData("1,234.56", 1234.56d)]
        [InlineData("0", 0d)]
        [InlineData("0,00", 0d)]
        [InlineData("0.00", 0d)]
        [InlineData("-500.25", -500.25d)]
        [InlineData("-500,25", -500.25d)]
        public void ValidNumber_ReturnsTrue(string input, double expected)
        {
            var result = StringFormatHelpers.TryParseNumber(input, out var value);

            result.Should().BeTrue();
            value.Should().BeApproximately(expected, 0.001d);
        }

        [Theory]
        [InlineData("50,00", 50d)]
        [InlineData("5,00", 5d)]
        public void CommaDecimalSeparator_ParsedCorrectlyRegardlessOfCulture(string input, double expected)
        {
            var result = StringFormatHelpers.TryParseNumber(input, out var value);

            result.Should().BeTrue();
            value.Should().BeApproximately(expected, 0.001d);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("abc")]
        public void InvalidInput_ReturnsFalse(string? input)
        {
            var result = StringFormatHelpers.TryParseNumber(input, out var value);

            result.Should().BeFalse();
            value.Should().Be(0d);
        }

        [Theory]
        [InlineData("1\u00A0234,56", 1234.56d)]
        [InlineData("1\u202F234,56", 1234.56d)]
        public void NonBreakingSpaces_ParsedAsThousandsSeparator(string input, double expected)
        {
            var result = StringFormatHelpers.TryParseNumber(input, out var value);

            result.Should().BeTrue();
            value.Should().BeApproximately(expected, 0.001d);
        }
    }

    public class TryParsePercentTests
    {
        [Theory]
        [InlineData("50%", 0.5d)]
        [InlineData("50,00%", 0.5d)]
        [InlineData("50.00%", 0.5d)]
        [InlineData("5%", 0.05d)]
        [InlineData("100%", 1d)]
        [InlineData("0%", 0d)]
        [InlineData("33,33%", 0.3333d)]
        public void ValidPercent_WithSymbol_ReturnsCorrectRatio(string input, double expected)
        {
            var result = StringFormatHelpers.TryParsePercent(input, out var value);

            result.Should().BeTrue();
            value.Should().BeApproximately(expected, 0.001d);
        }

        [Theory]
        [InlineData("50", 0.5d)]
        [InlineData("50,00", 0.5d)]
        [InlineData("5,00", 0.05d)]
        public void ValidPercent_WithoutSymbol_ReturnsCorrectRatio(string input, double expected)
        {
            var result = StringFormatHelpers.TryParsePercent(input, out var value);

            result.Should().BeTrue();
            value.Should().BeApproximately(expected, 0.001d);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("abc%")]
        public void InvalidInput_ReturnsFalse(string? input)
        {
            var result = StringFormatHelpers.TryParsePercent(input, out var value);

            result.Should().BeFalse();
            value.Should().Be(0d);
        }
    }

    public class TryParsePlnTests
    {
        [Theory]
        [InlineData("29409,00 zł", 29409d)]
        [InlineData("29 409,00 zł", 29409d)]
        [InlineData("29409.00 zł", 29409d)]
        [InlineData("29 409.00 zł", 29409d)]
        [InlineData("29409.00", 29409d)]
        [InlineData("29 409.00", 29409d)]
        [InlineData("1234,56zł", 1234.56d)]
        [InlineData("1 234,56 ZŁ", 1234.56d)]
        [InlineData("0,00 zł", 0d)]
        public void ValidPlnAmount_ReturnsCorrectAmount(string input, double expectedNet)
        {
            var result = StringFormatHelpers.TryParsePln(input, out var amount);

            result.Should().BeTrue();
            amount.Net.Should().BeApproximately(expectedNet, 0.001d);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("zł")]
        public void InvalidInput_ReturnsFalse(string? input)
        {
            var result = StringFormatHelpers.TryParsePln(input, out var amount);

            result.Should().BeFalse();
            amount.Net.Should().Be(0d);
        }

        [Fact]
        public void ParsedAmount_HasCorrectVatAndGross()
        {
            StringFormatHelpers.TryParsePln("1000,00 zł", out var amount);

            amount.Net.Should().Be(1000d);
            amount.Vat.Should().Be(230d);
            amount.Gross.Should().Be(1230d);
        }
    }
}
