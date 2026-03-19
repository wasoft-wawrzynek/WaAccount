using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record RemoveLastInterestRateChangeCommand(int MortgageId, string UserId) : IRequest;

public class RemoveLastInterestRateChangeCommandHandler(
    IInterestRateChangeRepository interestRateChangeRepository,
    IScheduleRebuildService mortgageScheduleRebuildService,
    ILogger<RemoveLastInterestRateChangeCommandHandler> logger) : IRequestHandler<RemoveLastInterestRateChangeCommand>
{
    public async Task Handle(RemoveLastInterestRateChangeCommand command, CancellationToken cancellationToken)
    {
        var latestChange = await interestRateChangeRepository.GetLatestByMortgageIdAsync(command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException("No WIBOR change to remove.");

        await interestRateChangeRepository.DeleteByIdAsync(latestChange.Id, cancellationToken);
        await mortgageScheduleRebuildService.RebuildAsync(command.MortgageId, command.UserId, cancellationToken);

        logger.LogInformation("Removed last WIBOR change {InterestRateChangeId} and rebuilt schedule for mortgage {MortgageId}", latestChange.Id, command.MortgageId);
    }
}
