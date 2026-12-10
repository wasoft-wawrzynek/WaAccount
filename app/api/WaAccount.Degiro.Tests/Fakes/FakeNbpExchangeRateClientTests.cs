using FluentAssertions;
using WaAccount.Common.Fakes;

namespace WaAccount.Degiro.Tests.Fakes;

public class FakeNbpExchangeRateClientTests
{
    private readonly FakeNbpExchangeRateClient _client = new();

    [Theory]
    [InlineData("USD", 2025, 1, 3, 3.93)]
    [InlineData("usd", 2025, 1, 10, 3.90)]
    [InlineData("EUR", 2025, 1, 19, 4.34)]
    public async Task GetRateToPlnAsync_ReturnsBasePlusDayOfYearStep(string currency, int year, int month, int day, double expectedRate)
    {
        var date = new DateTime(year, month, day);

        var result = await _client.GetRateToPlnAsync(currency, date);

        result.Should().NotBeNull();
        result!.Rate.Should().Be((decimal)expectedRate);
        result.EffectiveDate.Should().Be(date);
        result.CurrencyCode.Should().Be(currency.ToUpperInvariant());
    }

    [Fact]
    public async Task GetRateToPlnAsync_SameDateTwice_ReturnsSameRate()
    {
        var first = await _client.GetRateToPlnAsync("GBP", new DateTime(2025, 6, 2, 15, 30, 0));
        var second = await _client.GetRateToPlnAsync("GBP", new DateTime(2025, 6, 2));

        first.Should().NotBeNull();
        first!.Rate.Should().Be(second!.Rate);
        first.EffectiveDate.Should().Be(new DateTime(2025, 6, 2));
    }

    [Fact]
    public async Task GetRateToPlnAsync_Pln_ReturnsOne()
    {
        var result = await _client.GetRateToPlnAsync("PLN", new DateTime(2025, 6, 2));

        result.Should().NotBeNull();
        result!.Rate.Should().Be(1m);
    }

    [Fact]
    public async Task GetRateToPlnAsync_UnknownCurrency_ReturnsNull()
    {
        var result = await _client.GetRateToPlnAsync("XYZ", new DateTime(2025, 6, 2));

        result.Should().BeNull();
    }
}
