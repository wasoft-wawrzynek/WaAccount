using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Commands;

public record RemoveLastInterestRateChangeCommand(int MortgageId, string UserId) : IRequest;

public class RemoveLastInterestRateChangeCommandHandler(
    IMortgageRepository mortgageRepository,
    IScheduleRepository scheduleRepository,
    IInterestRateChangeRepository interestRateChangeRepository,
    ILogger<RemoveLastInterestRateChangeCommandHandler> logger) : IRequestHandler<RemoveLastInterestRateChangeCommand>
{
    public async Task Handle(RemoveLastInterestRateChangeCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        var latestChange = await interestRateChangeRepository.GetLatestByMortgageIdAsync(command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException("No WIBOR change to remove.");

        var latestVersion = await scheduleRepository.GetLatestVersionAsync(command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"No schedule found for mortgage {command.MortgageId}.");

        var canRemove = latestVersion.Trigger == ScheduleVersionTrigger.InterestRateChange
            && latestVersion.TriggerInterestRateChangeId == latestChange.Id;

        if (!canRemove)
        {
            throw new InvalidOperationException("Only the latest WIBOR change can be removed. Remove newer schedule changes first.");
        }

        await scheduleRepository.DeleteVersionAsync(latestVersion.Id, cancellationToken);
        await interestRateChangeRepository.DeleteByIdAsync(latestChange.Id, cancellationToken);

        logger.LogInformation("Removed last WIBOR change {InterestRateChangeId} and schedule version {ScheduleVersionId} for mortgage {MortgageId}",
            latestChange.Id, latestVersion.Id, mortgage.Id);
    }
}
