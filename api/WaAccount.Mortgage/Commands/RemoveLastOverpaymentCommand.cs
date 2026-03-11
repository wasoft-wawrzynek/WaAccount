using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Commands;

public record RemoveLastOverpaymentCommand(int MortgageId, string UserId) : IRequest;

public class RemoveLastOverpaymentCommandHandler(
    IMortgageRepository mortgageRepository,
    IScheduleRepository scheduleRepository,
    IOverpaymentRepository overpaymentRepository,
    ILogger<RemoveLastOverpaymentCommandHandler> logger) : IRequestHandler<RemoveLastOverpaymentCommand>
{
    public async Task Handle(RemoveLastOverpaymentCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        var latestOverpayment = await overpaymentRepository.GetLatestByMortgageIdAsync(command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException("No overpayment to remove.");

        var latestVersion = await scheduleRepository.GetLatestVersionAsync(command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"No schedule found for mortgage {command.MortgageId}.");

        var canRemove = latestVersion.Trigger == ScheduleVersionTrigger.Overpayment
            && latestVersion.TriggerOverpaymentId == latestOverpayment.Id;

        if (!canRemove)
        {
            throw new InvalidOperationException("Only the latest overpayment can be removed. Remove newer schedule changes first.");
        }

        await scheduleRepository.DeleteVersionAsync(latestVersion.Id, cancellationToken);
        await overpaymentRepository.DeleteByIdAsync(latestOverpayment.Id, cancellationToken);

        logger.LogInformation("Removed last overpayment {OverpaymentId} and schedule version {ScheduleVersionId} for mortgage {MortgageId}",
            latestOverpayment.Id, latestVersion.Id, mortgage.Id);
    }
}
