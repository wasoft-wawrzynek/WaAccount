using Google.Apis.Drive.v3;
using Google.Apis.Upload;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Models;
using WaAccount.Invoices.Services.Google;
using File = Google.Apis.Drive.v3.Data.File;

namespace WaAccount.Invoices.Services.Google.Drive;

public class GoogleDriveService(ILogger<GoogleDriveService> logger, IGoogleServiceFactory googleServiceFactory, IOptions<InvoicesOptions> options)
    : IGoogleDriveService, IDisposable
{
    private readonly GoogleDriveSettings _settings = options.Value.GoogleApi.Drive;
    private readonly Lazy<DriveService> _driveService = new(googleServiceFactory.CreateDriveService);

    public async Task<CloudStorageResult> UploadInvoiceAsync(byte[] fileContent, InvoiceData invoiceData)
    {
        var folderPath = new string[]
            {
                invoiceData.InvoiceDate.Year.ToString(),
                $"{invoiceData.InvoiceDate.Year}.{invoiceData.InvoiceDate.Month:D2}",
                "Przychód"
            };

        logger.LogInformation("Uploading file {FileName} to Google Drive path: /{FolderPath}", invoiceData.FileName, string.Join("/", folderPath));

        try
        {
            var targetFolderId = await EnsureFolderPathExistsAsync(folderPath);
            if (string.IsNullOrEmpty(targetFolderId))
            {
                return CloudStorageResult.CreateFailure("Failed to create or find target folder path");
            }

            var fileId = await UploadFileToFolderAsync(fileContent, invoiceData.FileName, targetFolderId);
            if (string.IsNullOrEmpty(fileId))
            {
                return CloudStorageResult.CreateFailure("Failed to upload file");
            }

            var fileUrl = await GetFileUrlAsync(fileId);
            logger.LogInformation("File {FileName} uploaded successfully to Google Drive path /{FolderPath} with ID {FileId}", invoiceData.FileName, string.Join("/", folderPath), fileId);

            return CloudStorageResult.CreateSuccess(fileId, fileUrl);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error uploading file {FileName} to Google Drive path /{FolderPath}", invoiceData.FileName, string.Join("/", folderPath));

            return CloudStorageResult.CreateFailure(ex.Message);
        }
    }

    public void Dispose()
    {
        if (_driveService.IsValueCreated)
        {
            _driveService.Value.Dispose();
        }
    }

    private async Task<string?> EnsureFolderPathExistsAsync(string[] folderPath)
    {
        if (string.IsNullOrEmpty(_settings.BaseFolderId))
        {
            logger.LogError("Base folder ID is not configured");
            return null;
        }

        var currentParentId = _settings.BaseFolderId;

        foreach (var folderName in folderPath)
        {
            var folderId = await FindFolderAsync(folderName, currentParentId);

            if (string.IsNullOrEmpty(folderId))
            {
                folderId = await CreateFolderAsync(folderName, currentParentId);
                if (string.IsNullOrEmpty(folderId))
                {
                    return null;
                }
            }
            currentParentId = folderId;
        }

        return currentParentId;
    }

    private async Task<string?> UploadFileToFolderAsync(byte[] fileContent, string fileName, string folderId)
    {
        var fileMetadata = new File
        {
            Name = fileName,
            Parents = new List<string> { folderId }
        };

        using var stream = new MemoryStream(fileContent);
        var request = _driveService.Value.Files.Create(fileMetadata, stream, "application/pdf");
        request.Fields = "id";

        var uploadedFile = await request.UploadAsync();

        if (uploadedFile.Status != UploadStatus.Completed)
        {
            logger.LogError("Upload failed (status: {Status}) with exception: {message}", uploadedFile.Status, uploadedFile.Exception?.Message);
            return null;
        }

        return request.ResponseBody?.Id;
    }

    private async Task<string?> FindFolderAsync(string folderName, string parentId)
    {
        try
        {
            var request = _driveService.Value.Files.List();
            request.Q = $"'{parentId}' in parents and mimeType='application/vnd.google-apps.folder' and trashed=false";
            request.Fields = "files(id, name)";
            request.PageSize = 100;

            var response = await request.ExecuteAsync();

            var folder = response.Files?.FirstOrDefault(f => f.Name == folderName);
            return folder == null ? null : folder.Id;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error searching for folder '{FolderName}' in parent {ParentId}", folderName, parentId);
            return null;
        }
    }

    private async Task<string?> CreateFolderAsync(string folderName, string parentId)
    {
        try
        {
            var folderMetadata = new File
            {
                Name = folderName,
                MimeType = "application/vnd.google-apps.folder",
                Parents = [parentId]
            };

            var request = _driveService.Value.Files.Create(folderMetadata);
            request.Fields = "id, name";

            var folder = await request.ExecuteAsync();
            var folderId = folder.Id;
            logger.LogInformation("Created new folder '{FolderName}' with ID {FolderId}", folderName, folderId);

            return folderId;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating folder '{FolderName}' in parent {ParentId}", folderName, parentId);
            return null;
        }
    }

    private async Task<string?> GetFileUrlAsync(string fileId)
    {
        try
        {
            var request = _driveService.Value.Files.Get(fileId);
            request.Fields = "webViewLink";

            var file = await request.ExecuteAsync();
            return file.WebViewLink;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to get web view link for file {FileId}", fileId);
            return null;
        }
    }
}