using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record UpdateOverpaymentCommand(int MortgageId, string UserId, int OverpaymentId, UpdateOverpaymentRequest Request) : IRequest;

public class UpdateOverpaymentCommandHandler(
    IMortgageProjectionService mortgageProjectionService,
    ILogger<UpdateOverpaymentCommandHandler> logger) : IRequestHandler<UpdateOverpaymentCommand>
{
    public async Task Handle(UpdateOverpaymentCommand command, CancellationToken cancellationToken)
    {
        var snapshot = await mortgageProjectionService.LoadSnapshotAsync(command.MortgageId, command.UserId, cancellationToken);
        snapshot.UpdateOverpayment(command.OverpaymentId, command.Request.Amount, command.Request.PaymentDate);

        var projection = mortgageProjectionService.Calculate(snapshot);
        await mortgageProjectionService.PersistAsync(snapshot, projection, cancellationToken);

        logger.LogInformation("Updated overpayment {OverpaymentId} for mortgage {MortgageId}", command.OverpaymentId, command.MortgageId);
    }
}