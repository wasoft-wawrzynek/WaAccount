namespace WaAccount.Invoices.Contract;

public class ProcessInvoiceRequest
{
    public required int Year { get; set; }
    public required int Month { get; set; }

    /// <summary>
    /// Details to be included in the invoice (number, dates, amounts, etc.). If not provided, the details will be read from Google Sheets.
    /// </summary>
    public InvoiceDetails? Invoice { get; set; }

    /// <summary>
    /// Target email address to send the invoice to. If not provided, the default from configuration will be used.
    /// </summary>
    public string? RecipientEmail { get; set; }

    /// <summary>
    /// Recipient's name for personalization in the email. If not provided, the default from configuration will be used.
    /// </summary>
    public string? RecipientName { get; set; }

    /// <summary>
    /// ID of the base folder in Google Drive where the invoice should be uploaded. If not provided, the default from configuration will be used.
    /// </summary>
    public string? BaseFolderId { get; set; }
}
