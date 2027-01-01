using System.Net;
using System.Text;
using FluentAssertions;
using Google;
using Google.Apis.Drive.v3;
using Google.Apis.Http;
using Google.Apis.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;
using WaAccount.Common.Google;

namespace WaAccount.Invoices.Tests.Unit;

public class GoogleDriveServiceTests
{
    private const string EmptyList = """{ "files": [] }""";
    private const string CreatedFolder = """{ "id": "new-folder", "name": "2026" }""";

    [Fact]
    public async Task FindFolderPathAsync_WhenLookupFails_ThrowsAndCreatesNothing()
    {
        var handler = new StubDriveHandler(HttpStatusCode.Forbidden, "{}");
        using var drive = CreateService(handler);

        var act = () => drive.FindFolderPathAsync("base", ["2026"], true);

        await act.Should().ThrowAsync<GoogleApiException>();
        handler.CreateCalls.Should().Be(0);
    }

    [Fact]
    public async Task FindFolderPathAsync_WhenFolderIsMissing_CreatesIt()
    {
        var handler = new StubDriveHandler(HttpStatusCode.OK, EmptyList);
        using var drive = CreateService(handler);

        var folderId = await drive.FindFolderPathAsync("base", ["2026"], true);

        folderId.Should().Be("new-folder");
        handler.CreateCalls.Should().Be(1);
    }

    private static GoogleDriveService CreateService(StubDriveHandler handler)
    {
        var factory = Substitute.For<IGoogleServiceFactory>();
        factory.CreateDriveService().Returns(new DriveService(new BaseClientService.Initializer
        {
            HttpClientFactory = new StubHttpClientFactory(handler),
            DefaultExponentialBackOffPolicy = ExponentialBackOffPolicy.None
        }));

        return new GoogleDriveService(Substitute.For<ILogger<GoogleDriveService>>(), factory);
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : HttpClientFactory
    {
        protected override HttpMessageHandler CreateHandler(CreateHttpClientArgs args) => handler;
    }

    private sealed class StubDriveHandler(HttpStatusCode lookupStatus, string lookupBody) : HttpMessageHandler
    {
        public int CreateCalls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Post)
            {
                CreateCalls++;
                return Task.FromResult(JsonResponse(HttpStatusCode.OK, CreatedFolder));
            }

            return Task.FromResult(JsonResponse(lookupStatus, lookupBody));
        }

        private static HttpResponseMessage JsonResponse(HttpStatusCode status, string body) => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
