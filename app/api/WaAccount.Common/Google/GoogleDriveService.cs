using Google.Apis.Drive.v3;
using Google.Apis.Upload;
using Microsoft.Extensions.Logging;
using File = Google.Apis.Drive.v3.Data.File;

namespace WaAccount.Common.Google;

public interface IGoogleDriveService
{
    /// <summary>
    /// Returns the id of the folder at <paramref name="folderPath"/> below the parent folder; creates missing folders when <paramref name="create"/> is true. Null when a folder is missing and was not created. Throws when a lookup fails, so nothing is created on a transient error.
    /// </summary>
    Task<string?> FindFolderPathAsync(string parentFolderId, IReadOnlyList<string> folderPath, bool create);

    /// <summary>
    /// Uploads a file into the folder and returns its id, or null when the upload did not complete.
    /// </summary>
    Task<string?> UploadFileAsync(string folderId, string fileName, string mimeType, byte[] content);

    /// <summary>
    /// Returns the id of a non-trashed file with the given name and MIME type directly in the folder, or null when there is none. Throws when the lookup fails.
    /// </summary>
    Task<string?> FindFileAsync(string folderId, string fileName, string mimeType);

    /// <summary>
    /// Returns the web view link of the file, or null when it cannot be read.
    /// </summary>
    Task<string?> GetFileUrlAsync(string fileId);

    /// <summary>
    /// Creates an empty Google spreadsheet in the folder and returns its id.
    /// </summary>
    Task<string?> CreateSpreadsheetAsync(string folderId, string name, CancellationToken cancellationToken = default);
}

public class GoogleDriveService(ILogger<GoogleDriveService> logger, IGoogleServiceFactory googleServiceFactory) : IGoogleDriveService, IDisposable
{
    private const string FolderMimeType = "application/vnd.google-apps.folder";
    private const string SpreadsheetMimeType = "application/vnd.google-apps.spreadsheet";

    private readonly Lazy<DriveService> _driveService = new(googleServiceFactory.CreateDriveService);

    public async Task<string?> FindFolderPathAsync(string parentFolderId, IReadOnlyList<string> folderPath, bool create)
    {
        if (string.IsNullOrEmpty(parentFolderId))
        {
            logger.LogError("Base folder ID is not configured");
            return null;
        }

        var currentParentId = parentFolderId;
        foreach (var folderName in folderPath)
        {
            var folderId = await FindItemAsync(currentParentId, folderName, FolderMimeType);
            if (string.IsNullOrEmpty(folderId) && create)
            {
                folderId = await CreateFolderAsync(folderName, currentParentId);
            }

            if (string.IsNullOrEmpty(folderId))
            {
                return null;
            }

            currentParentId = folderId;
        }

        return currentParentId;
    }

    public async Task<string?> UploadFileAsync(string folderId, string fileName, string mimeType, byte[] content)
    {
        var fileMetadata = new File { Name = fileName, Parents = [folderId] };

        using var stream = new MemoryStream(content);
        var request = _driveService.Value.Files.Create(fileMetadata, stream, mimeType);
        request.Fields = "id";

        var upload = await request.UploadAsync();
        if (upload.Status != UploadStatus.Completed)
        {
            logger.LogError("Upload of {FileName} failed (status: {Status}): {Message}", fileName, upload.Status, upload.Exception?.Message);
            return null;
        }

        return request.ResponseBody?.Id;
    }

    public Task<string?> FindFileAsync(string folderId, string fileName, string mimeType) => FindItemAsync(folderId, fileName, mimeType);

    public async Task<string?> GetFileUrlAsync(string fileId)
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

    public async Task<string?> CreateSpreadsheetAsync(string folderId, string name, CancellationToken cancellationToken = default)
    {
        var metadata = new File { Name = name, MimeType = SpreadsheetMimeType, Parents = [folderId] };
        var request = _driveService.Value.Files.Create(metadata);
        request.Fields = "id";

        var spreadsheet = await request.ExecuteAsync(cancellationToken);
        return spreadsheet.Id;
    }

    public void Dispose()
    {
        if (_driveService.IsValueCreated)
        {
            _driveService.Value.Dispose();
        }
    }

    private async Task<string?> FindItemAsync(string parentId, string itemName, string mimeType)
    {
        try
        {
            var request = _driveService.Value.Files.List();
            request.Q = $"'{parentId}' in parents and mimeType='{mimeType}' and name='{itemName.Replace("\\", "\\\\").Replace("'", "\\'")}' and trashed=false";
            request.Fields = "files(id, name)";
            request.PageSize = 100;

            var response = await request.ExecuteAsync();
            return response.Files?.FirstOrDefault(f => f.Name == itemName)?.Id;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error searching for item '{ItemName}' in parent {ParentId}", itemName, parentId);
            throw;
        }
    }

    private async Task<string?> CreateFolderAsync(string folderName, string parentId)
    {
        try
        {
            var folderMetadata = new File { Name = folderName, MimeType = FolderMimeType, Parents = [parentId] };
            var request = _driveService.Value.Files.Create(folderMetadata);
            request.Fields = "id, name";

            var folder = await request.ExecuteAsync();
            logger.LogInformation("Created new folder '{FolderName}' with ID {FolderId}", folderName, folder.Id);
            return folder.Id;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating folder '{FolderName}' in parent {ParentId}", folderName, parentId);
            return null;
        }
    }
}
