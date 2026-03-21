using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record DeleteOverpaymentCommand(int MortgageId, string UserId, int OverpaymentId) : IRequest;

public class DeleteOverpaymentCommandHandler(
    IMortgageRepository mortgageRepository,
    IOverpaymentRepository overpaymentRepository,
    IScheduleRebuildService mortgageScheduleRebuildService,
    ILogger<DeleteOverpaymentCommandHandler> logger) : IRequestHandler<DeleteOverpaymentCommand>
{
    public async Task Handle(DeleteOverpaymentCommand command, CancellationToken cancellationToken)
    {
        _ = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        var overpayment = await overpaymentRepository.GetByIdAsync(command.OverpaymentId, command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Overpayment {command.OverpaymentId} not found for mortgage {command.MortgageId}.");

        await overpaymentRepository.DeleteByIdAsync(overpayment.Id, cancellationToken);
        await mortgageScheduleRebuildService.RebuildAsync(command.MortgageId, command.UserId, cancellationToken);

        logger.LogInformation("Deleted overpayment {OverpaymentId} from mortgage {MortgageId}", command.OverpaymentId, command.MortgageId);
    }
}