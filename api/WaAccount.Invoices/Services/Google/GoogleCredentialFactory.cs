using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Microsoft.Extensions.Logging;
using WaAccount.Invoices.Configuration;

namespace WaAccount.Invoices.Services.Google;

/// <summary>
/// Factory for creating Google API credentials using OAuth authentication
/// </summary>
public class OAuthCredentialFactory : IGoogleCredentialFactory
{
    private readonly GoogleApiOptions _settings;
    private readonly ILogger<OAuthCredentialFactory> _logger;

    public OAuthCredentialFactory(ILogger<OAuthCredentialFactory> logger, GoogleApiOptions settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger;

        if (string.IsNullOrEmpty(_settings.ClientId) ||
            string.IsNullOrEmpty(_settings.ClientSecret) ||
            string.IsNullOrEmpty(_settings.RefreshToken))
        {
            throw new InvalidOperationException("OAuth authentication requires ClientId, ClientSecret, and RefreshToken to be configured.");
        }
    }

    public ICredential CreateCredential(params string[] scopes)
    {
        try
        {
            var clientSecrets = new ClientSecrets
            {
                ClientId = _settings.ClientId,
                ClientSecret = _settings.ClientSecret
            };

            var tokenResponse = new TokenResponse
            {
                RefreshToken = _settings.RefreshToken
            };

            var credential = new UserCredential(new GoogleAuthorizationCodeFlow(
                new GoogleAuthorizationCodeFlow.Initializer
                {
                    ClientSecrets = clientSecrets,
                    Scopes = scopes
                }), "user", tokenResponse);

            _logger.LogInformation("Google API credential initialized with OAuth 2.0 user authentication");
            return credential;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google API credential with OAuth authentication");
            throw;
        }
    }
}
