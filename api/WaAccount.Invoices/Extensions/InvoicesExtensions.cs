using Microsoft.AspNetCore.Mvc;
using WaAccount.Invoices.Models;

namespace WaAccount.Invoices.Extensions;

public static class InvoicesExtensions
{
    public static IActionResult ToActionResult(this ProcessInvoiceResult result)
    {
        return result switch
        {
            ProcessInvoiceResult.Success success => new OkObjectResult(new
            {
                message = "Invoice processed successfully",
                driveFileUrl = success.DriveFileUrl
            }),

            ProcessInvoiceResult.AlreadyProcessed alreadyProcessed => new OkObjectResult(new
            {
                message = "Invoice has already been processed for this month"
            }),

            ProcessInvoiceResult.ReminderSent reminderSent => new OkObjectResult(new
            {
                message = "Invoice data is not ready yet. Reminder email sent.",
                recipientEmail = reminderSent.RecipientEmail
            }),

            ProcessInvoiceResult.UploadFailed uploadFailed => new ObjectResult(new
            {
                message = "Failed to upload invoice to Google Drive",
                error = uploadFailed.ErrorMessage
            })
            { StatusCode = 500 },

            ProcessInvoiceResult.EmailFailed emailFailed => new ObjectResult(new
            {
                message = "Failed to send invoice email",
                recipientEmail = emailFailed.RecipientEmail,
                driveFileUrl = emailFailed.DriveFileUrl,
                error = emailFailed.ErrorMessage
            })
            { StatusCode = 500 },

            ProcessInvoiceResult.ReminderFailed reminderFailed => new ObjectResult(new
            {
                message = "Failed to send invoice reminder email",
                error = reminderFailed.ErrorMessage
            })
            { StatusCode = 500 },

            ProcessInvoiceResult.ProcessingError error => new ObjectResult(new
            {
                message = "Error processing invoice",
                error = error.ErrorMessage
            })
            { StatusCode = 500 },

            _ => new ObjectResult(new
            {
                message = "An unexpected error occurred"
            })
            { StatusCode = 500 }
        };
    }
}
