using Microsoft.AspNetCore.Mvc;
using WaAccount.Invoices.Domain;

namespace WaAccount.Invoices.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult(this ProcessInvoiceResult result)
    {
        return result switch
        {
            ProcessInvoiceResult.Success success => new OkObjectResult(new
            {
                resultType = "success",
                message = "Invoice processed successfully",
                driveFileUrl = success.DriveFileUrl
            }),

            ProcessInvoiceResult.AlreadyProcessed alreadyProcessed => new OkObjectResult(new
            {
                resultType = "already_processed",
                message = "Invoice has already been processed for this month"
            }),

            ProcessInvoiceResult.ReminderSent reminderSent => new OkObjectResult(new
            {
                resultType = "reminder_sent",
                message = "Invoice data is not ready yet. Reminder email sent.",
                recipientEmail = reminderSent.RecipientEmail
            }),

            ProcessInvoiceResult.UploadFailed uploadFailed => new ObjectResult(new
            {
                resultType = "upload_failed",
                message = "Failed to upload invoice to Google Drive",
                error = uploadFailed.ErrorMessage
            })
            { StatusCode = 500 },

            ProcessInvoiceResult.EmailFailed emailFailed => new ObjectResult(new
            {
                resultType = "email_failed",
                message = "Failed to send invoice email",
                recipientEmail = emailFailed.RecipientEmail,
                driveFileUrl = emailFailed.DriveFileUrl,
                error = emailFailed.ErrorMessage
            })
            { StatusCode = 500 },

            ProcessInvoiceResult.ReminderFailed reminderFailed => new ObjectResult(new
            {
                resultType = "reminder_failed",
                message = "Failed to send invoice reminder email",
                error = reminderFailed.ErrorMessage
            })
            { StatusCode = 500 },

            ProcessInvoiceResult.ProcessingError error => new ObjectResult(new
            {
                resultType = "processing_error",
                message = "Error processing invoice",
                error = error.ErrorMessage
            })
            { StatusCode = 500 },

            _ => new ObjectResult(new
            {
                resultType = "unexpected_error",
                message = "An unexpected error occurred"
            })
            { StatusCode = 500 }
        };
    }
}
