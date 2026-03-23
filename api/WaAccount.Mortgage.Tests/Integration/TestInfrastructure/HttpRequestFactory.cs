using Microsoft.AspNetCore.Http;
using System.Text;
using System.Text.Json;

namespace WaAccount.Mortgage.Tests.Integration;

internal static class HttpRequestFactory
{
    public static HttpRequest Create()
    {
        return new DefaultHttpContext().Request;
    }

    public static HttpRequest CreateEmptyJson()
    {
        return CreateJson<object?>(null);
    }

    public static HttpRequest CreateJson<TBody>(TBody body)
    {
        var request = new DefaultHttpContext().Request;
        var payload = JsonSerializer.Serialize(body);
        var bytes = Encoding.UTF8.GetBytes(payload);

        request.ContentType = "application/json";
        request.Body = new MemoryStream(bytes);
        request.Body.Position = 0;

        return request;
    }
}
