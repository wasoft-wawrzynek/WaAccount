using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Microsoft.Extensions.Logging;

namespace WaAccount.Common.Google;

public interface IGoogleCredentialFactory
{
    /// <summary>
    /// Creates a Google credential limited to the given API scopes.
    /// </summary>
    ICredential CreateCredential(params string[] scopes);
}

/// <summary>
/// Creates Google credentials from the OAuth refresh token obtained with <c>ops/google-oauth</c>.
/// </summary>
public class OAuthCredentialFactory : IGoogleCredentialFactory
{
    private readonly GoogleApiOptions _settings;
    private readonly ILogger<OAuthCredentialFactory> _logger;

    public OAuthCredentialFactory(ILogger<OAuthCredentialFactory> logger, GoogleApiOptions settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger;

        if (string.IsNullOrEmpty(_settings.ClientId) || string.IsNullOrEmpty(_settings.ClientSecret) || string.IsNullOrEmpty(_settings.RefreshToken))
        {
            throw new InvalidOperationException("OAuth authentication requires ClientId, ClientSecret, and RefreshToken to be configured.");
        }
    }

    public ICredential CreateCredential(params string[] scopes)
    {
        try
        {
            var clientSecrets = new ClientSecrets { ClientId = _settings.ClientId, ClientSecret = _settings.ClientSecret };
            var tokenResponse = new TokenResponse { RefreshToken = _settings.RefreshToken };
            var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer { ClientSecrets = clientSecrets, Scopes = scopes });

            _logger.LogInformation("Google API credential initialized with OAuth 2.0 user authentication");
            return new UserCredential(flow, "user", tokenResponse);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google API credential with OAuth authentication");
            throw;
        }
    }
}
