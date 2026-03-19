using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record AddInterestRateChangeCommand(int MortgageId, string UserId, AddInterestRateChangeRequest Request) : IRequest;

public class AddInterestRateChangeCommandHandler(
    IMortgageRepository mortgageRepository,
    IInterestRateChangeRepository interestRateChangeRepository,
    IScheduleRebuildService mortgageScheduleRebuildService,
    ILogger<AddInterestRateChangeCommandHandler> logger) : IRequestHandler<AddInterestRateChangeCommand>
{
    public async Task Handle(AddInterestRateChangeCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        // Effective date is automatically derived from the WIBOR cycle.
        // Each new rate change occupies the next cycle slot after the latest recorded one.
        var wiborFrequencyMonths = (int)mortgage.WiborFrequency;
        var latestEffectiveDate = mortgage.InterestRateChanges
            .OrderByDescending(r => r.EffectiveDate)
            .Select(r => (DateTime?)r.EffectiveDate)
            .FirstOrDefault()
            ?? mortgage.LoanStartDate;
        var effectiveDate = latestEffectiveDate.AddMonths(wiborFrequencyMonths);
        effectiveDate = DateTime.SpecifyKind(effectiveDate, DateTimeKind.Utc);

        var interestRateChange = new Database.Models.InterestRateChange
        {
            MortgageId = command.MortgageId,
            NewWiborRate = command.Request.NewWiborRate,
            EffectiveDate = effectiveDate,
            CreatedAt = DateTime.UtcNow
        };

        await interestRateChangeRepository.AddAsync(interestRateChange, cancellationToken);
        await mortgageScheduleRebuildService.RebuildAsync(command.MortgageId, command.UserId, cancellationToken);

        logger.LogInformation("Added interest rate change to mortgage {MortgageId}, new WIBOR: {NewWiborRate}, effective: {EffectiveDate}",
            command.MortgageId, command.Request.NewWiborRate, effectiveDate);
    }
}
