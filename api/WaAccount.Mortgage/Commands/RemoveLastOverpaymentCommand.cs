using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record RemoveLastOverpaymentCommand(int MortgageId, string UserId) : IRequest;

public class RemoveLastOverpaymentCommandHandler(
    IOverpaymentRepository overpaymentRepository,
    IScheduleRebuildService mortgageScheduleRebuildService,
    ILogger<RemoveLastOverpaymentCommandHandler> logger) : IRequestHandler<RemoveLastOverpaymentCommand>
{
    public async Task Handle(RemoveLastOverpaymentCommand command, CancellationToken cancellationToken)
    {
        var latestOverpayment = await overpaymentRepository.GetLatestByMortgageIdAsync(command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException("No overpayment to remove.");

        await overpaymentRepository.DeleteByIdAsync(latestOverpayment.Id, cancellationToken);
        await mortgageScheduleRebuildService.RebuildAsync(command.MortgageId, command.UserId, cancellationToken);

        logger.LogInformation("Removed last overpayment {OverpaymentId} and rebuilt schedule for mortgage {MortgageId}", latestOverpayment.Id, command.MortgageId);
    }
}
