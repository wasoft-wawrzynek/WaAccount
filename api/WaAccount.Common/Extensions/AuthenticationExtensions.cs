using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Text.Json;

namespace WaAccount.Common.Auth;

public static class AuthenticationExtensions
{
    public static ClientPrincipal? GetClientPrincipal(this HttpRequestData req)
    {
        if (!req.Headers.TryGetValues("x-ms-client-principal", out var headerValues))
        {
            return null;
        }

        var header = headerValues.FirstOrDefault();
        if (string.IsNullOrEmpty(header))
        {
            return null;
        }

        try
        {
            var decoded = Convert.FromBase64String(header);
            var json = Encoding.UTF8.GetString(decoded);

            var principal = JsonSerializer.Deserialize<ClientPrincipal>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return principal;
        }
        catch
        {
            return null;
        }
    }

    public static bool IsAuthenticated(this HttpRequestData req) => req.GetClientPrincipal() != null;

    public static string? GetUserId(this HttpRequestData req) => req.GetClientPrincipal()?.UserId;

    public static string? GetUserEmail(this HttpRequestData req) => req.GetClientPrincipal()?.UserDetails;

    public static bool IsSuperAdmin(this IConfiguration configuration, string userEmail)
    {
        var adminEmails = configuration.GetSection("AdminEmails").Get<string[]>();
        return adminEmails != null && adminEmails.Any(e => string.Equals(e, userEmail, StringComparison.OrdinalIgnoreCase));
    }
}
