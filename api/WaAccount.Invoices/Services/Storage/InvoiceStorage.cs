using Microsoft.Extensions.Logging;
using WaAccount.Common.Google;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Extensions;

namespace WaAccount.Invoices.Services.Storage;

public interface IInvoiceStorage
{
    /// <summary>
    /// Uploads the invoice to the year/month income folder under the base folder, creating missing folders.
    /// </summary>
    Task<CloudStorageResult> UploadInvoiceAsync(byte[] fileContent, InvoiceData invoiceData, string baseFolderId);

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

public class InvoiceStorage(ILogger<InvoiceStorage> logger, IGoogleDriveService drive) : IInvoiceStorage
{
    private const string PdfMimeType = "application/pdf";

    public async Task<CloudStorageResult> UploadInvoiceAsync(byte[] fileContent, InvoiceData invoiceData, string baseFolderId)
    {
        var folderPath = GetInvoiceFolderPath(invoiceData.InvoiceDate.Year, invoiceData.InvoiceDate.Month);

        try
        {
            var targetFolderId = await drive.FindFolderPathAsync(baseFolderId, folderPath, true);
            if (string.IsNullOrEmpty(targetFolderId))
            {
                return CloudStorageResult.CreateFailure("Failed to create or find target folder path");
            }

            var fileId = await drive.UploadFileAsync(targetFolderId, invoiceData.FileName, PdfMimeType, fileContent);
            if (string.IsNullOrEmpty(fileId))
            {
                return CloudStorageResult.CreateFailure("Failed to upload file");
            }

            var fileUrl = await drive.GetFileUrlAsync(fileId);
            logger.LogInformation("Invoice {FileName} uploaded to Google Drive path /{FolderPath} with ID {FileId}", invoiceData.FileName, string.Join("/", folderPath), fileId);

            return CloudStorageResult.CreateSuccess(fileId, fileUrl);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error uploading invoice {FileName} to Google Drive path /{FolderPath}", invoiceData.FileName, string.Join("/", folderPath));
            return CloudStorageResult.CreateFailure(ex.Message);
        }
    }

    public async Task<string?> GetInvoiceFileUrlAsync(int year, int month, string baseFolderId)
    {
        try
        {
            var targetFolderId = await drive.FindFolderPathAsync(baseFolderId, GetInvoiceFolderPath(year, month), false);
            if (string.IsNullOrEmpty(targetFolderId))
            {
                return null;
            }

            foreach (var fileName in GetInvoiceFileNameCandidates(year, month))
            {
                var fileId = await drive.FindFileAsync(targetFolderId, fileName, PdfMimeType);
                if (!string.IsNullOrEmpty(fileId))
                {
                    return await drive.GetFileUrlAsync(fileId);
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error getting invoice file URL for {Year}/{Month}", year, month);
            return null;
        }
    }

    private static string[] GetInvoiceFolderPath(int year, int month) => [year.ToString(), $"{year}.{month:D2}", "Przychód"];

    private static string[] GetInvoiceFileNameCandidates(int year, int month)
    {
        var currentName = InvoiceExtensions.BuildFileName(year, month);
        var legacyName = $"Faktura_1_{month}_{year}.pdf";

        return currentName == legacyName ? [currentName] : [currentName, legacyName];
    }
}
