using System.Text;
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
    private readonly OAuthSettings _settings;
    private readonly ILogger<OAuthCredentialFactory> _logger;

    public OAuthCredentialFactory(OAuthSettings settings, ILogger<OAuthCredentialFactory> logger)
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

/// <summary>
/// Factory for creating Google API credentials using Service Account JSON
/// </summary>
public class ServiceAccountJsonCredentialFactory : IGoogleCredentialFactory
{
    private readonly ServiceAccountJsonSettings _settings;
    private readonly ILogger<ServiceAccountJsonCredentialFactory> _logger;

    public ServiceAccountJsonCredentialFactory(ServiceAccountJsonSettings settings, ILogger<ServiceAccountJsonCredentialFactory> logger)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger;

        if (string.IsNullOrEmpty(_settings.KeyJson))
        {
            throw new InvalidOperationException("Service account JSON key is required.");
        }
    }

    public ICredential CreateCredential(params string[] scopes)
    {
        try
        {
            var keyBytes = Encoding.UTF8.GetBytes(_settings.KeyJson);
            using var stream = new MemoryStream(keyBytes);

            var credential = GoogleCredential.FromStream(stream).CreateScoped(scopes);

            _logger.LogInformation("Google API credential initialized with service account JSON authentication");
            return credential;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google API credential with service account JSON authentication");
            throw;
        }
    }
}

/// <summary>
/// Factory for creating Google API credentials using Service Account file
/// </summary>
public class ServiceAccountFileCredentialFactory : IGoogleCredentialFactory
{
    private readonly ServiceAccountFileSettings _settings;
    private readonly ILogger<ServiceAccountFileCredentialFactory> _logger;

    public ServiceAccountFileCredentialFactory(ServiceAccountFileSettings settings, ILogger<ServiceAccountFileCredentialFactory> logger)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger;

        if (string.IsNullOrEmpty(_settings.KeyPath))
        {
            throw new InvalidOperationException("Service account key file path is required.");
        }

        if (!File.Exists(_settings.KeyPath))
        {
            throw new FileNotFoundException($"Service account key file not found: {_settings.KeyPath}");
        }
    }

    public ICredential CreateCredential(params string[] scopes)
    {
        try
        {
            using var stream = new FileStream(_settings.KeyPath, FileMode.Open, FileAccess.Read);

            var credential = GoogleCredential.FromStream(stream).CreateScoped(scopes);

            _logger.LogInformation("Google API credential initialized with service account file authentication from {KeyPath}", _settings.KeyPath);
            return credential;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google API credential with service account file authentication from {KeyPath}", _settings.KeyPath);
            throw;
        }
    }
}
