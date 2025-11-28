using Microsoft.AspNetCore.Http;

namespace WaAccount.Api.Extensions;

public static class RequestExtensions
{
    public static async Task<T?> ToDto<T>(this HttpRequest request)
    {
        if (request.ContentLength == 0)
        {
            return default;
        }
        return await request.ReadFromJsonAsync<T>();
    }
}
