using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record SetDisbursementDateCommand(int MortgageId, string UserId, int DisbursementId, SetDisbursementDateRequest Request) : IRequest;

public class SetDisbursementDateCommandHandler(
    IMortgageProjectionService mortgageProjectionService,
    ILogger<SetDisbursementDateCommandHandler> logger) : IRequestHandler<SetDisbursementDateCommand>
{
    public async Task Handle(SetDisbursementDateCommand command, CancellationToken cancellationToken)
    {
        var snapshot = await mortgageProjectionService.LoadSnapshotAsync(command.MortgageId, command.UserId, cancellationToken);
        snapshot.SetDisbursementDate(command.DisbursementId, command.Request.DisbursementDate);

        var projection = mortgageProjectionService.Calculate(snapshot);
        await mortgageProjectionService.PersistAsync(snapshot, projection, cancellationToken);

        logger.LogInformation(
            "Updated disbursement date for disbursement {DisbursementId} in mortgage {MortgageId}. IsCleared={IsCleared}",
            command.DisbursementId,
            command.MortgageId,
            !command.Request.DisbursementDate.HasValue);
    }
}