using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record DeleteOverpaymentCommand(int MortgageId, string UserId, int OverpaymentId) : IRequest;

public class DeleteOverpaymentCommandHandler(
    IMortgageProjectionService mortgageProjectionService,
    ILogger<DeleteOverpaymentCommandHandler> logger) : IRequestHandler<DeleteOverpaymentCommand>
{
    public async Task Handle(DeleteOverpaymentCommand command, CancellationToken cancellationToken)
    {
        var snapshot = await mortgageProjectionService.LoadSnapshotAsync(command.MortgageId, command.UserId, cancellationToken);
        snapshot.DeleteOverpayment(command.OverpaymentId);

        var projection = mortgageProjectionService.Calculate(snapshot);
        await mortgageProjectionService.PersistAsync(snapshot, projection, cancellationToken);

        logger.LogInformation("Deleted overpayment {OverpaymentId} from mortgage {MortgageId}", command.OverpaymentId, command.MortgageId);
    }
}