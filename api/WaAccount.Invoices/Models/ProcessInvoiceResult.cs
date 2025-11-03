namespace WaAccount.Invoices.Models;

/// <summary>
/// Base class for invoice processing results. Use pattern matching to handle different outcomes.
/// </summary>
public abstract record ProcessInvoiceResult(bool IsSuccess)
{
    /// <summary>
    /// Invoice was successfully processed and uploaded to Google Drive
    /// </summary>
    public sealed record Success(string DriveFileUrl) : ProcessInvoiceResult(true);

    /// <summary>
    /// Invoice already exists for this period - no action taken
    /// </summary>
    public sealed record AlreadyProcessed() : ProcessInvoiceResult(true);

    /// <summary>
    /// Time log data is not ready yet - reminder email was sent
    /// </summary>
    public sealed record ReminderSent(string RecipientEmail) : ProcessInvoiceResult(true);

    /// <summary>
    /// Failed to send reminder email when time log was not ready
    /// </summary>
    public sealed record ReminderFailed(string ErrorMessage) : ProcessInvoiceResult(false);

    /// <summary>
    /// Failed to upload invoice to Google Drive
    /// </summary>
    public sealed record UploadFailed(string ErrorMessage) : ProcessInvoiceResult(false);

    /// <summary>
    /// Failed to send invoice email
    /// </summary>
    public sealed record EmailFailed(string RecipientEmail, string DriveFileUrl, string ErrorMessage) : ProcessInvoiceResult(false);

    /// <summary>
    /// General processing error
    /// </summary>
    public sealed record ProcessingError(string ErrorMessage) : ProcessInvoiceResult(false);
}