using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record AddOverpaymentCommand(int MortgageId, string UserId, AddOverpaymentRequest Request) : IRequest;

public class AddOverpaymentCommandHandler(
    IMortgageProjectionService mortgageProjectionService,
    ILogger<AddOverpaymentCommandHandler> logger) : IRequestHandler<AddOverpaymentCommand>
{
    public async Task Handle(AddOverpaymentCommand command, CancellationToken cancellationToken)
    {
        var snapshot = await mortgageProjectionService.LoadSnapshotAsync(command.MortgageId, command.UserId, cancellationToken);
        snapshot.AddOverpayment(command.Request.Amount, command.Request.PaymentDate);

        var projection = mortgageProjectionService.Calculate(snapshot);
        await mortgageProjectionService.PersistAsync(snapshot, projection, cancellationToken);

        logger.LogInformation("Added overpayment of {Amount} to mortgage {MortgageId}", command.Request.Amount, command.MortgageId);
    }
}
