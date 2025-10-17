using System.Text;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;

namespace WaAccount.Invoices.Services.Storage;

public class OAuthDriveServiceFactory : IDriveServiceFactory
{
    private readonly OAuthSettings _settings;
    private readonly string _applicationName;
    private readonly ILogger<OAuthDriveServiceFactory> _logger;

    public OAuthDriveServiceFactory(IOptions<InvoicesOptions> options, ILogger<OAuthDriveServiceFactory> logger)
    {
        var config = options.Value.GoogleDrive;
        _settings = config.OAuth ?? throw new InvalidOperationException("OAuth settings not configured");
        _applicationName = config.ApplicationName;
        _logger = logger;

        if (string.IsNullOrEmpty(_settings.ClientId) || 
            string.IsNullOrEmpty(_settings.ClientSecret) || 
            string.IsNullOrEmpty(_settings.RefreshToken))
        {
            throw new InvalidOperationException("OAuth authentication requires ClientId, ClientSecret, and RefreshToken to be configured.");
        }
    }

    public DriveService CreateDriveService()
    {
        try
        {
            var clientSecrets = new ClientSecrets
            {
                ClientId = _settings.ClientId,
                ClientSecret = _settings.ClientSecret
            };

            var tokenResponse = new Google.Apis.Auth.OAuth2.Responses.TokenResponse
            {
                RefreshToken = _settings.RefreshToken
            };

            var credential = new UserCredential(new GoogleAuthorizationCodeFlow(
                new GoogleAuthorizationCodeFlow.Initializer
                {
                    ClientSecrets = clientSecrets,
                    Scopes = new[] { DriveService.Scope.DriveFile }
                }), "user", tokenResponse);

            var service = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = _applicationName,
            });

            _logger.LogInformation("Google Drive service initialized with OAuth 2.0 user authentication");
            return service;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google Drive service with OAuth authentication");
            throw;
        }
    }
}

public class ServiceAccountJsonDriveServiceFactory : IDriveServiceFactory
{
    private readonly ServiceAccountJsonSettings _settings;
    private readonly string _applicationName;
    private readonly ILogger<ServiceAccountJsonDriveServiceFactory> _logger;

    public ServiceAccountJsonDriveServiceFactory(IOptions<InvoicesOptions> options, ILogger<ServiceAccountJsonDriveServiceFactory> logger)
    {
        var config = options.Value.GoogleDrive;
        _settings = config.ServiceAccountJson ?? throw new InvalidOperationException("ServiceAccountJson settings not configured");
        _applicationName = config.ApplicationName;
        _logger = logger;

        if (string.IsNullOrEmpty(_settings.KeyJson))
        {
            throw new InvalidOperationException("Service account JSON key is required.");
        }
    }

    public DriveService CreateDriveService()
    {
        try
        {
            var keyBytes = Encoding.UTF8.GetBytes(_settings.KeyJson);
            using var stream = new MemoryStream(keyBytes);
            
            var credential = GoogleCredential.FromStream(stream).CreateScoped(DriveService.Scope.DriveFile);

            var service = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = _applicationName,
            });

            _logger.LogInformation("Google Drive service initialized with service account JSON authentication");
            return service;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google Drive service with service account JSON authentication");
            throw;
        }
    }
}

public class ServiceAccountFileDriveServiceFactory : IDriveServiceFactory
{
    private readonly ServiceAccountFileSettings _settings;
    private readonly string _applicationName;
    private readonly ILogger<ServiceAccountFileDriveServiceFactory> _logger;

    public ServiceAccountFileDriveServiceFactory(IOptions<InvoicesOptions> options, ILogger<ServiceAccountFileDriveServiceFactory> logger)
    {
        var config = options.Value.GoogleDrive;
        _settings = config.ServiceAccountFile ?? throw new InvalidOperationException("ServiceAccountFile settings not configured");
        _applicationName = config.ApplicationName;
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

    public DriveService CreateDriveService()
    {
        try
        {
            using var stream = new FileStream(_settings.KeyPath, FileMode.Open, FileAccess.Read);
            
            var credential = GoogleCredential.FromStream(stream).CreateScoped(DriveService.Scope.DriveFile);

            var service = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = _applicationName,
            });

            _logger.LogInformation("Google Drive service initialized with service account file authentication from {KeyPath}", _settings.KeyPath);
            return service;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google Drive service with service account file authentication from {KeyPath}", _settings.KeyPath);
            throw;
        }
    }
}