using Microsoft.Azure.Functions.Worker.Http;
using System.Text;
using System.Text.Json;

namespace WaAccount.Api.Auth;

public class ClientPrincipal
{
    public string? UserId { get; set; }
    public string? UserDetails { get; set; }
    public string? IdentityProvider { get; set; }
    public List<string> UserRoles { get; set; } = new();
    public List<Claim> Claims { get; set; } = new();
}

public class Claim
{
    public string? Typ { get; set; }
    public string? Val { get; set; }
}

public static class AuthenticationExtensions
{
    public static ClientPrincipal? GetClientPrincipal(this HttpRequestData req)
    {
        // Try to get the header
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
            // Decode base64
            var decoded = Convert.FromBase64String(header);
            var json = Encoding.UTF8.GetString(decoded);

            // Parse JSON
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

    public static bool IsAuthenticated(this HttpRequestData req)
    {
        return req.GetClientPrincipal() != null;
    }

    public static string? GetUserId(this HttpRequestData req)
    {
        return req.GetClientPrincipal()?.UserId;
    }

    public static string? GetUserEmail(this HttpRequestData req)
    {
        return req.GetClientPrincipal()?.UserDetails;
    }
}
