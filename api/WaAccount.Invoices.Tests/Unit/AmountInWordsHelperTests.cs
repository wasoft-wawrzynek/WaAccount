using FluentAssertions;
using WaAccount.Invoices.Helpers;

namespace WaAccount.Invoices.Tests.Unit;

public class AmountInWordsHelperTests
{
    [Theory]
    [InlineData(0, "zero złotych 00/100")]
    [InlineData(1, "jeden złoty 00/100")]
    [InlineData(2, "dwa złote 00/100")]
    [InlineData(5, "pięć złotych 00/100")]
    [InlineData(11, "jedenaście złotych 00/100")]
    [InlineData(12, "dwanaście złotych 00/100")]
    [InlineData(14, "czternaście złotych 00/100")]
    [InlineData(21, "dwadzieścia jeden złoty 00/100")]
    [InlineData(22, "dwadzieścia dwa złote 00/100")]
    [InlineData(25, "dwadzieścia pięć złotych 00/100")]
    [InlineData(101, "sto jeden złoty 00/100")]
    [InlineData(112, "sto dwanaście złotych 00/100")]
    [InlineData(173.07, "sto siedemdziesiąt trzy złote 07/100")]
    [InlineData(1000, "tysiąc złotych 00/100")]
    [InlineData(2000, "dwa tysiące złotych 00/100")]
    [InlineData(5000, "pięć tysięcy złotych 00/100")]
    [InlineData(36173.07, "trzydzieści sześć tysięcy sto siedemdziesiąt trzy złote 07/100")]
    [InlineData(1000000, "jeden milion złotych 00/100")]
    [InlineData(2000000, "dwa miliony złotych 00/100")]
    [InlineData(5000000, "pięć milionów złotych 00/100")]
    [InlineData(1001001.01, "jeden milion tysiąc jeden złoty 01/100")]
    public void ToPolishZlotyInWords_ReturnsExpectedText(double amount, string expected)
    {
        var result = AmountInWordsHelper.ToPolishZlotyInWords(amount);

        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(1.004, "jeden złoty 00/100")]
    [InlineData(1.005, "jeden złoty 01/100")]
    [InlineData(0.995, "jeden złoty 00/100")]
    [InlineData(2.675, "dwa złote 68/100")]
    public void ToPolishZlotyInWords_RoundsUsingAwayFromZero(double amount, string expected)
    {
        var result = AmountInWordsHelper.ToPolishZlotyInWords(amount);

        result.Should().Be(expected);
    }

    [Fact]
    public void ToPolishZlotyInWords_NegativeAmount_ThrowsArgumentOutOfRangeException()
    {
        Action action = () => AmountInWordsHelper.ToPolishZlotyInWords(-0.01);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void ToPolishZlotyInWords_NotFiniteAmount_ThrowsArgumentOutOfRangeException()
    {
        var invalidValues = new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity };

        foreach (var value in invalidValues)
        {
            Action action = () => AmountInWordsHelper.ToPolishZlotyInWords(value);
            action.Should().Throw<ArgumentOutOfRangeException>();
        }
    }
}