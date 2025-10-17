using Google.Apis.Drive.v3;
using Google.Apis.Upload;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;
using File = Google.Apis.Drive.v3.Data.File;

namespace WaAccount.Invoices.Services.Storage;

public class GoogleDriveStorageService(IDriveServiceFactory driveServiceFactory, IOptions<InvoicesOptions> options, ILogger<GoogleDriveStorageService> logger)
    : ICloudStorageService, IDisposable
{
    private readonly GoogleDriveSettings _settings = options.Value.GoogleDrive;
    private readonly Lazy<DriveService> _driveService = new(driveServiceFactory.CreateDriveService);

    public async Task<CloudStorageResult> UploadFileWithPathAsync(byte[] fileContent, string fileName, string[] folderPath)
    {
        logger.LogInformation("Uploading file {FileName} to Google Drive path: /{FolderPath}", fileName, string.Join("/", folderPath));

        try
        {
            var targetFolderId = await EnsureFolderPathExistsAsync(folderPath);
            if (string.IsNullOrEmpty(targetFolderId))
            {
                return CloudStorageResult.CreateFailure("Failed to create or find target folder path");
            }

            var fileId = await UploadFileToFolderAsync(fileContent, fileName, targetFolderId);
            if (string.IsNullOrEmpty(fileId))
            {
                return CloudStorageResult.CreateFailure("Failed to upload file");
            }

            var fileUrl = await GetFileUrlAsync(fileId);
            logger.LogInformation("File {FileName} uploaded successfully to Google Drive path /{FolderPath} with ID {FileId}", fileName, string.Join("/", folderPath), fileId);

            return CloudStorageResult.CreateSuccess(fileId, fileUrl);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error uploading file {FileName} to Google Drive path /{FolderPath}", fileName, string.Join("/", folderPath));

            return CloudStorageResult.CreateFailure(ex.Message);
        }
    }

    public async Task<bool> DeleteFileAsync(string fileId)
    {
        logger.LogInformation("Deleting file {FileId} from Google Drive", fileId);

        try
        {
            await _driveService.Value.Files.Delete(fileId).ExecuteAsync();
            logger.LogInformation("File {FileId} deleted successfully from Google Drive", fileId);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting file {FileId} from Google Drive", fileId);
            return false;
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
            currentParentId = await GetOrCreateFolderAsync(folderName, currentParentId);
            if (string.IsNullOrEmpty(currentParentId))
            {
                return null;
            }
        }

        return currentParentId;
    }

    private async Task<string?> GetOrCreateFolderAsync(string folderName, string parentId)
    {
        var existingFolderId = await FindFolderAsync(folderName, parentId);

        if (!string.IsNullOrEmpty(existingFolderId))
        {
            logger.LogDebug("Found existing folder {FolderName} with ID {FolderId}", folderName, existingFolderId);
            return existingFolderId;
        }

        var newFolderId = await CreateFolderAsync(folderName, parentId);
        if (string.IsNullOrEmpty(newFolderId))
        {
            logger.LogError("Failed to create folder {FolderName} in parent {ParentId}", folderName, parentId);
            return null;
        }

        logger.LogInformation("Created new folder {FolderName} with ID {FolderId}", folderName, newFolderId);
        return newFolderId;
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

    private async Task<string?> FindFolderAsync(string folderName, string parentId)
    {
        try
        {
            var request = _driveService.Value.Files.List();
            request.Q = $"name='{folderName}' and '{parentId}' in parents and mimeType='application/vnd.google-apps.folder' and trashed=false";
            request.Fields = "files(id, name)";

            var response = await request.ExecuteAsync();
            return response.Files?.FirstOrDefault()?.Id;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error searching for folder {FolderName} in parent {ParentId}", folderName, parentId);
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
                Parents = new List<string> { parentId }
            };

            var request = _driveService.Value.Files.Create(folderMetadata);
            request.Fields = "id, name";

            var folder = await request.ExecuteAsync();
            return folder.Id;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating folder {FolderName} in parent {ParentId}", folderName, parentId);
            return null;
        }
    }
}