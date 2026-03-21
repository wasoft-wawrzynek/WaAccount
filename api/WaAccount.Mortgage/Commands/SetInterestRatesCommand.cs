using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record SetInterestRatesCommand(int MortgageId, string UserId, SetInterestRatesRequest Request) : IRequest;

public class SetInterestRatesCommandHandler(
    IMortgageRepository mortgageRepository,
    IInterestRateChangeRepository interestRateChangeRepository,
    IScheduleRebuildService mortgageScheduleRebuildService,
    ILogger<SetInterestRatesCommandHandler> logger) : IRequestHandler<SetInterestRatesCommand>
{
    public async Task Handle(SetInterestRatesCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        var request = command.Request;

        if (request.Rates.Count == 0)
        {
            await interestRateChangeRepository.ReplaceAllAsync(command.MortgageId, [], cancellationToken);
            return;
        }

        var firstRateDate = GetFirstRateDate(request, mortgage);
        var wiborFrequencyMonths = (int)mortgage.WiborFrequency;
        var newChanges = request.Rates
            .Select((rate, index) => new Database.Models.InterestRateChange
            {
                MortgageId = command.MortgageId,
                NewWiborRate = rate,
                EffectiveDate = firstRateDate.AddMonths(index * wiborFrequencyMonths),
                CreatedAt = DateTime.UtcNow
            })
            .ToList();

        await interestRateChangeRepository.ReplaceAllAsync(command.MortgageId, newChanges, cancellationToken);
        await mortgageScheduleRebuildService.RebuildAsync(command.MortgageId, command.UserId, cancellationToken);

        logger.LogInformation("Set {RateCount} interest rate changes for mortgage {MortgageId}, first date: {FirstRateDate}", newChanges.Count, command.MortgageId, firstRateDate);
    }

    private static DateTime GetFirstRateDate(SetInterestRatesRequest request, Database.Models.Mortgage mortgage)
    {
        if (request.FirstRateDate.HasValue)
        {
            return DateTime.SpecifyKind(request.FirstRateDate.Value, DateTimeKind.Utc);
        }
        var existingFirst = mortgage.InterestRateChanges
            .OrderBy(r => r.EffectiveDate)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("First rate date is required when no rates have been set yet.");

        return existingFirst.EffectiveDate;
    }
}
