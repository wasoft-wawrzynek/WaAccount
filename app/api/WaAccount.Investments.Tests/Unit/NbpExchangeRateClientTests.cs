using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using WaAccount.Common.Currency;

namespace WaAccount.Investments.Tests.Unit;

public class NbpExchangeRateClientTests
{
    private static readonly DateTime Date = new(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetRateToPlnAsync_WhenNbpReturnsServerError_CachesNullBriefly()
    {
        var (client, cache) = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        var result = await client.GetRateToPlnAsync("EUR", Date);

        result.Should().BeNull();
        cache.Expirations.Should().ContainSingle().Which.Should().Be(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task GetRateToPlnAsync_WhenNoRateWithinLookback_CachesNullForFullDuration()
    {
        var (client, cache) = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        var result = await client.GetRateToPlnAsync("EUR", Date);

        result.Should().BeNull();
        cache.Expirations.Should().ContainSingle().Which.Should().Be(TimeSpan.FromMinutes(60));
    }

    [Fact]
    public async Task GetRateToPlnAsync_WhenRateFound_CachesItForFullDuration()
    {
        var (client, cache) = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """{"code":"EUR","rates":[{"effectiveDate":"2026-01-05","mid":4.2512}]}""",
                Encoding.UTF8,
                "application/json"),
        });

        var result = await client.GetRateToPlnAsync("EUR", Date);

        result.Should().NotBeNull();
        result!.Rate.Should().Be(4.2512m);
        cache.Expirations.Should().ContainSingle().Which.Should().Be(TimeSpan.FromMinutes(60));
    }

    private static (NbpExchangeRateClient Client, RecordingMemoryCache Cache) CreateClient(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var httpClient = new HttpClient(new StubHandler(respond)) { BaseAddress = new Uri("https://nbp.test/") };
        var cache = new RecordingMemoryCache();
        return (new NbpExchangeRateClient(httpClient, cache), cache);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }

    private sealed class RecordingMemoryCache : IMemoryCache
    {
        private readonly MemoryCache inner = new(new MemoryCacheOptions());
        private readonly List<ICacheEntry> entries = [];

        public IEnumerable<TimeSpan?> Expirations => entries.Select(item => item.AbsoluteExpirationRelativeToNow);

        public ICacheEntry CreateEntry(object key)
        {
            var entry = inner.CreateEntry(key);
            entries.Add(entry);
            return entry;
        }

        public void Remove(object key) => inner.Remove(key);

        public bool TryGetValue(object key, out object? value) => inner.TryGetValue(key, out value);

        public void Dispose() => inner.Dispose();
    }
}
