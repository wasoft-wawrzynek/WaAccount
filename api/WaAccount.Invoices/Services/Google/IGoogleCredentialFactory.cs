using Google.Apis.Auth.OAuth2;

namespace WaAccount.Invoices.Services.Google;

/// <summary>
/// Factory for creating Google API credentials
/// </summary>
public interface IGoogleCredentialFactory
{
    /// <summary>
    /// Creates a Google credential with the specified scopes
    /// </summary>
    /// <param name="scopes">The API scopes to request</param>
    /// <returns>A configured GoogleCredential</returns>
    ICredential CreateCredential(params string[] scopes);
}
