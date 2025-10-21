using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Services.Google;

namespace WaAccount.Invoices.Services.Storage;

public class OAuthDriveServiceFactory : IDriveServiceFactory
{
    private readonly GoogleDriveSettings _settings;
    private readonly IGoogleCredentialFactory _credentialFactory;
    private readonly ILogger<OAuthDriveServiceFactory> _logger;

    public OAuthDriveServiceFactory(
        IOptions<InvoicesOptions> options,
        ILogger<OAuthDriveServiceFactory> logger,
        ILoggerFactory loggerFactory)
    {
        var config = options.Value.GoogleDrive;
        _settings = config;
        _logger = logger;

        if (config.OAuth == null)
        {
            throw new InvalidOperationException("OAuth settings not configured");
        }

        _credentialFactory = new OAuthCredentialFactory(
            config.OAuth,
            loggerFactory.CreateLogger<OAuthCredentialFactory>());
    }

    public DriveService CreateDriveService()
    {
        try
        {
            var credential = _credentialFactory.CreateCredential(DriveService.Scope.Drive);

            var service = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = _settings.ApplicationName,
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
    private readonly GoogleDriveSettings _settings;
    private readonly IGoogleCredentialFactory _credentialFactory;
    private readonly ILogger<ServiceAccountJsonDriveServiceFactory> _logger;

    public ServiceAccountJsonDriveServiceFactory(
        IOptions<InvoicesOptions> options,
        ILogger<ServiceAccountJsonDriveServiceFactory> logger,
        ILoggerFactory loggerFactory)
    {
        var config = options.Value.GoogleDrive;
        _settings = config;
        _logger = logger;

        if (config.ServiceAccountJson == null)
        {
            throw new InvalidOperationException("ServiceAccountJson settings not configured");
        }

        _credentialFactory = new ServiceAccountJsonCredentialFactory(
            config.ServiceAccountJson,
            loggerFactory.CreateLogger<ServiceAccountJsonCredentialFactory>());
    }

    public DriveService CreateDriveService()
    {
        try
        {
            var credential = _credentialFactory.CreateCredential(DriveService.Scope.Drive);

            var service = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = _settings.ApplicationName,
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
    private readonly GoogleDriveSettings _settings;
    private readonly IGoogleCredentialFactory _credentialFactory;
    private readonly ILogger<ServiceAccountFileDriveServiceFactory> _logger;

    public ServiceAccountFileDriveServiceFactory(
        IOptions<InvoicesOptions> options,
        ILogger<ServiceAccountFileDriveServiceFactory> logger,
        ILoggerFactory loggerFactory)
    {
        var config = options.Value.GoogleDrive;
        _settings = config;
        _logger = logger;

        if (config.ServiceAccountFile == null)
        {
            throw new InvalidOperationException("ServiceAccountFile settings not configured");
        }

        _credentialFactory = new ServiceAccountFileCredentialFactory(
            config.ServiceAccountFile,
            loggerFactory.CreateLogger<ServiceAccountFileCredentialFactory>());
    }

    public DriveService CreateDriveService()
    {
        try
        {
            var credential = _credentialFactory.CreateCredential(DriveService.Scope.Drive);

            var service = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = _settings.ApplicationName,
            });

            _logger.LogInformation("Google Drive service initialized with service account file authentication from {KeyPath}", _settings.ServiceAccountFile?.KeyPath);
            return service;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google Drive service with service account file authentication");
            throw;
        }
    }
}