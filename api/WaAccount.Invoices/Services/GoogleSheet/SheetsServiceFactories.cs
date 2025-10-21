using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Services.Google;

namespace WaAccount.Invoices.Services.GoogleSheet;

public class OAuthSheetsServiceFactory : ISheetsServiceFactory
{
    private readonly GoogleSheetSettings _settings;
    private readonly IGoogleCredentialFactory _credentialFactory;
    private readonly ILogger<OAuthSheetsServiceFactory> _logger;

    public OAuthSheetsServiceFactory(IOptions<InvoicesOptions> options, ILogger<OAuthSheetsServiceFactory> logger, ILoggerFactory loggerFactory)
    {
        var config = options.Value.GoogleSheet;
        _settings = config;
        _logger = logger;

        if (config.OAuth == null)
        {
            throw new InvalidOperationException("OAuth settings not configured");
        }

        _credentialFactory = new OAuthCredentialFactory(config.OAuth, loggerFactory.CreateLogger<OAuthCredentialFactory>());
    }

    public SheetsService CreateSheetsService()
    {
        try
        {
            var credential = _credentialFactory.CreateCredential(SheetsService.Scope.SpreadsheetsReadonly);

            var service = new SheetsService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = _settings.ApplicationName,
            });

            _logger.LogInformation("Google Sheets service initialized with OAuth 2.0 user authentication");
            return service;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google Sheets service with OAuth authentication");
            throw;
        }
    }
}

public class ServiceAccountJsonSheetsServiceFactory : ISheetsServiceFactory
{
    private readonly GoogleSheetSettings _settings;
    private readonly IGoogleCredentialFactory _credentialFactory;
    private readonly ILogger<ServiceAccountJsonSheetsServiceFactory> _logger;

    public ServiceAccountJsonSheetsServiceFactory(
        IOptions<InvoicesOptions> options,
        ILogger<ServiceAccountJsonSheetsServiceFactory> logger,
        ILoggerFactory loggerFactory)
    {
        var config = options.Value.GoogleSheet;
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

    public SheetsService CreateSheetsService()
    {
        try
        {
            var credential = _credentialFactory.CreateCredential(SheetsService.Scope.SpreadsheetsReadonly);

            var service = new SheetsService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = _settings.ApplicationName,
            });

            _logger.LogInformation("Google Sheets service initialized with service account JSON authentication");
            return service;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google Sheets service with service account JSON authentication");
            throw;
        }
    }
}

public class ServiceAccountFileSheetsServiceFactory : ISheetsServiceFactory
{
    private readonly GoogleSheetSettings _settings;
    private readonly IGoogleCredentialFactory _credentialFactory;
    private readonly ILogger<ServiceAccountFileSheetsServiceFactory> _logger;

    public ServiceAccountFileSheetsServiceFactory(
        IOptions<InvoicesOptions> options,
        ILogger<ServiceAccountFileSheetsServiceFactory> logger,
        ILoggerFactory loggerFactory)
    {
        var config = options.Value.GoogleSheet;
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

    public SheetsService CreateSheetsService()
    {
        try
        {
            var credential = _credentialFactory.CreateCredential(SheetsService.Scope.SpreadsheetsReadonly);

            var service = new SheetsService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = _settings.ApplicationName,
            });

            _logger.LogInformation("Google Sheets service initialized with service account file authentication from {KeyPath}", _settings.ServiceAccountFile?.KeyPath);
            return service;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Google Sheets service with service account file authentication");
            throw;
        }
    }
}
