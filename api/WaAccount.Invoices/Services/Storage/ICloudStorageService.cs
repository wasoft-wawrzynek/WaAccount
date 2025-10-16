namespace WaAccount.Invoices.Services.Storage;

public interface ICloudStorageService
{
    Task<CloudStorageResult> UploadFileWithPathAsync(byte[] fileContent, string fileName, string[] folderPath);
    Task<bool> DeleteFileAsync(string fileId);
}

public class CloudStorageResult
{
    private CloudStorageResult(bool success, string? fileUrl, string? errorMessage)
    {
        Success = success;
        FileUrl = fileUrl;
        ErrorMessage = errorMessage;
    }

    public bool Success { get; set; }
    public string? FileUrl { get; set; }
    public string? ErrorMessage { get; set; }

    public static CloudStorageResult CreateSuccess(string fileId, string? fileUrl = null) => new(true, fileUrl, null);

    public static CloudStorageResult CreateFailure(string errorMessage) => new(false, null, errorMessage);
}