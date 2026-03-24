using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Invoices.Services;

namespace WaAccount.Schedules.Functions;

public class InvoicesScheduledFunctions(ILogger<InvoicesScheduledFunctions> logger, IInvoiceService invoiceService)
{
    [Function("Invoices_ProcessInvoiceScheduled")]
    public async Task ProcessInvoiceScheduled([TimerTrigger("0 0 8 23-31 * *")] TimerInfo timerInfo)
    {
        if (!GetScheduledDates().Contains(DateOnly.FromDateTime(DateTime.UtcNow.Date)))
        {
            return;
        }

        logger.LogInformation("Scheduled invoice generation triggered...");

        try
        {
            var result = await invoiceService.ProcessInvoiceAsync();
            if (result.IsSuccess)
            {
                logger.LogInformation("Scheduled invoice processed successfully.");
            }
            else
            {
                logger.LogError("Scheduled invoice processing failed.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing scheduled invoice");
        }
    }

    private static IEnumerable<DateOnly> GetScheduledDates()
    {
        var lastBusinessDay = GetLastBusinessDayOfMonth(DateTime.UtcNow.Year, DateTime.UtcNow.Month);
        return [lastBusinessDay.AddDays(-3), lastBusinessDay.AddDays(-1), lastBusinessDay];
    }

    private static DateOnly GetLastBusinessDayOfMonth(int year, int month)
    {
        var lastDayOfMonth = new DateOnly(month == 12 ? year + 1 : year, month == 12 ? 1 : month + 1, 1).AddDays(-1);

        while (lastDayOfMonth.DayOfWeek == DayOfWeek.Saturday || lastDayOfMonth.DayOfWeek == DayOfWeek.Sunday)
        {
            lastDayOfMonth = lastDayOfMonth.AddDays(-1);
        }

        return lastDayOfMonth;
    }
}