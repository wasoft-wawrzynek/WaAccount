using Google.Apis.Drive.v3;
using Google.Apis.Upload;
using Microsoft.Extensions.Logging;
using WaAccount.Invoices.Domain;
using File = Google.Apis.Drive.v3.Data.File;

namespace WaAccount.Invoices.Services.Google.Drive;

public class GoogleDriveService(ILogger<GoogleDriveService> logger, IGoogleServiceFactory googleServiceFactory) : IGoogleDriveService, IDisposable
{
    private readonly Lazy<DriveService> _driveService = new(googleServiceFactory.CreateDriveService);

    public async Task<CloudStorageResult> UploadInvoiceAsync(byte[] fileContent, InvoiceData invoiceData, string baseFolderId)
    {
        var folderPath = GetInvoiceFolderPath(invoiceData.InvoiceDate.Year, invoiceData.InvoiceDate.Month);

        logger.LogInformation("Uploading file {FileName} to Google Drive path: /{FolderPath}", invoiceData.FileName, string.Join("/", folderPath));

        try
        {
            var targetFolderId = await FindFolderPathAsync(baseFolderId, folderPath, true);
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

    public async Task<bool> InvoiceFileExistsAsync(int year, int month, string baseFolderId)
    {
        var fileName = $"Faktura_1_{month}_{year}.pdf";
        var folderPath = GetInvoiceFolderPath(year, month);

        logger.LogInformation("Checking if invoice file {FileName} exists in Google Drive path: /{FolderPath}", fileName, string.Join("/", folderPath));

        try
        {
            var targetFolderId = await FindFolderPathAsync(baseFolderId, folderPath, false);
            if (string.IsNullOrEmpty(targetFolderId))
            {
                logger.LogInformation("Folder path does not exist, invoice file not found");
                return false;
            }

            var fileId = await FindFileAsync(fileName, targetFolderId);
            var exists = !string.IsNullOrEmpty(fileId);
            
            logger.LogInformation("Invoice file {FileName} {Status} in Google Drive", fileName, exists ? "exists" : "does not exist");
            return exists;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error checking if invoice file {FileName} exists", fileName);
            return false;
        }
    }

    public async Task<string?> GetInvoiceFileUrlAsync(int year, int month, string baseFolderId)
    {
        var fileName = $"Faktura_1_{month}_{year}.pdf";
        var folderPath = GetInvoiceFolderPath(year, month);

        try
        {
            var targetFolderId = await FindFolderPathAsync(baseFolderId, folderPath, false);
            if (string.IsNullOrEmpty(targetFolderId))
                return null;

            var fileId = await FindFileAsync(fileName, targetFolderId);
            if (string.IsNullOrEmpty(fileId))
                return null;

            return await GetFileUrlAsync(fileId);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error getting invoice file URL for {Year}/{Month}", year, month);
            return null;
        }
    }

    public void Dispose()
    {
        if (_driveService.IsValueCreated)
        {
            _driveService.Value.Dispose();
        }
    }

    private static string[] GetInvoiceFolderPath(int year, int month) => [year.ToString(), $"{year}.{month:D2}", "Przychód"];

    private async Task<string?> FindFolderPathAsync(string baseFolderId, string[] folderPath, bool create)
    {
        if (string.IsNullOrEmpty(baseFolderId))
        {
            logger.LogError("Base folder ID is not configured");
            return null;
        }

        var currentParentId = baseFolderId;

        foreach (var folderName in folderPath)
        {
            var folderId = await FindFolderAsync(folderName, currentParentId);

            if (string.IsNullOrEmpty(folderId))
            {
                if (create)
                {
                    folderId = await CreateFolderAsync(folderName, currentParentId);
                }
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

    private async Task<string?> FindItemAsync(string parentId, string itemName, string mimeType)
    {
        try
        {
            var request = _driveService.Value.Files.List();
            request.Q = $"'{parentId}' in parents and mimeType='{mimeType}' and trashed=false";
            request.Fields = "files(id, name)";
            request.PageSize = 100;

            var response = await request.ExecuteAsync();

            return response.Files?.FirstOrDefault(f => f.Name == itemName)?.Id;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error searching for item '{ItemName}' in parent {ParentId}", itemName, parentId);
            return null;
        }
    }

    private async Task<string?> FindFolderAsync(string folderName, string parentId) => await FindItemAsync(parentId, folderName, "application/vnd.google-apps.folder");

    private async Task<string?> FindFileAsync(string fileName, string parentId) => await FindItemAsync(parentId, fileName, "application/pdf");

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