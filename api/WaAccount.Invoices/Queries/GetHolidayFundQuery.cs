using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Dto;
using WaAccount.Invoices.Services;

namespace WaAccount.Invoices.Queries;

public record GetHolidayFundQuery(int Year, int Month) : IRequest<HolidayFundCalculationResult?>;

public class GetHolidayFundQueryHandler(
    ILogger<GetHolidayFundQueryHandler> logger, 
    IInvoiceDataProvider invoiceDataProvider, 
    IHolidayFundCalculator holidayFundCalculator,
    IOptions<InvoicesOptions> options) 
    : IRequestHandler<GetHolidayFundQuery, HolidayFundCalculationResult?>
{
    private static readonly DateOnly HolidayFundStart = new(2026, 7, 1);

    public async Task<HolidayFundCalculationResult?> Handle(GetHolidayFundQuery request, CancellationToken cancellationToken)
    {
        if (new DateOnly(request.Year, request.Month, 1) < HolidayFundStart)
        {
            return null;
        }

        try
        {
            var isReady = await invoiceDataProvider.IsTimeLogReady(request.Year, request.Month);
            if (!isReady)
            {
                return null;
            }

            var invoiceData = await invoiceDataProvider.GetInvoiceDataAsync(request.Year, request.Month, options.Value.PurchaseNumber);
            return holidayFundCalculator.Calculate(invoiceData);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to calculate holiday fund for {Year}/{Month}", request.Year, request.Month);
            return null;
        }
    }
}
