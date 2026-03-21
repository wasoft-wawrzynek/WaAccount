using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record SetDisbursementDateCommand(int MortgageId, string UserId, int DisbursementId, SetDisbursementDateRequest Request) : IRequest;

public class SetDisbursementDateCommandHandler(
    IMortgageRepository mortgageRepository,
    ITrancheRepository trancheRepository,
    IScheduleRebuildService mortgageScheduleRebuildService,
    ILogger<SetDisbursementDateCommandHandler> logger) : IRequestHandler<SetDisbursementDateCommand>
{
    public async Task Handle(SetDisbursementDateCommand command, CancellationToken cancellationToken)
    {
        _ = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        var tranche = await trancheRepository.GetByIdAsync(command.DisbursementId, command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Disbursement {command.DisbursementId} not found for mortgage {command.MortgageId}.");

        tranche.DisbursementDate = command.Request.DisbursementDate.HasValue
            ? DateTime.SpecifyKind(command.Request.DisbursementDate.Value, DateTimeKind.Utc)
            : null;
        await trancheRepository.UpdateAsync(tranche, cancellationToken);
        await mortgageScheduleRebuildService.RebuildAsync(command.MortgageId, command.UserId, cancellationToken);

        logger.LogInformation(
            "Updated disbursement date for disbursement {DisbursementId} in mortgage {MortgageId}. IsCleared={IsCleared}",
            command.DisbursementId,
            command.MortgageId,
            !command.Request.DisbursementDate.HasValue);
    }
}