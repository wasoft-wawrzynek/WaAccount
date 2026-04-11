using WaAccount.Invoices.Domain;

namespace WaAccount.Invoices.Services.Google.Drive;

public interface IGoogleDriveService
{
    Task<CloudStorageResult> UploadInvoiceAsync(byte[] fileContent, InvoiceData invoiceData, string baseFolderId);
    
    Task<bool> InvoiceFileExistsAsync(int year, int month, string baseFolderId);

    /// <summary>
    /// Returns the Google Drive web view link for an existing invoice file, or null if not found.
    /// </summary>
    Task<string?> GetInvoiceFileUrlAsync(int year, int month, string baseFolderId);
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