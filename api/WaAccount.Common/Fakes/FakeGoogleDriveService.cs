using WaAccount.Common.ExternalServices;
using WaAccount.Common.Google;

namespace WaAccount.Common.Fakes;

/// <summary>
/// Google Drive on the local disk: folders and files live under <c>.local/outbox/drive/</c>; an id is the item's path relative to that folder.
/// </summary>
public class FakeGoogleDriveService(LocalDirectory localDirectory) : IGoogleDriveService
{
    private string DriveRoot => Path.Combine(localDirectory.Outbox, "drive");

    public Task<string?> FindFolderPathAsync(string parentFolderId, IReadOnlyList<string> folderPath, bool create)
    {
        if (string.IsNullOrEmpty(parentFolderId))
        {
            return Task.FromResult<string?>(null);
        }

        var id = string.Join('/', new[] { parentFolderId }.Concat(folderPath).Select(LocalDirectory.SafeSegment));
        var directory = ToPath(id);
        if (!Directory.Exists(directory))
        {
            if (!create)
            {
                return Task.FromResult<string?>(null);
            }

            Directory.CreateDirectory(directory);
        }

        return Task.FromResult<string?>(id);
    }

    public async Task<string?> UploadFileAsync(string folderId, string fileName, string mimeType, byte[] content)
    {
        var id = $"{folderId}/{LocalDirectory.SafeSegment(fileName)}";
        Directory.CreateDirectory(ToPath(folderId));
        await File.WriteAllBytesAsync(ToPath(id), content);
        return id;
    }

    public Task<string?> FindFileAsync(string folderId, string fileName, string mimeType)
    {
        var id = $"{folderId}/{LocalDirectory.SafeSegment(fileName)}";
        return Task.FromResult(File.Exists(ToPath(id)) ? id : null);
    }

    public Task<string?> GetFileUrlAsync(string fileId)
    {
        var path = ToPath(fileId);
        return Task.FromResult(File.Exists(path) ? new Uri(path).AbsoluteUri : null);
    }

    public Task<string?> CreateSpreadsheetAsync(string folderId, string name, CancellationToken cancellationToken = default)
    {
        var id = $"{folderId}/{LocalDirectory.SafeSegment(name)}";
        Directory.CreateDirectory(ToPath(id));
        return Task.FromResult<string?>(id);
    }

    private string ToPath(string id) => Path.Combine([DriveRoot, .. id.Split('/')]);
}
