using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record RecordDisbursementCommand(int MortgageId, string UserId, RecordDisbursementRequest Request) : IRequest;

public class RecordDisbursementCommandHandler(
    ITrancheRepository trancheRepository,
    IScheduleRebuildService mortgageScheduleRebuildService,
    ILogger<RecordDisbursementCommandHandler> logger) : IRequestHandler<RecordDisbursementCommand>
{
    public async Task Handle(RecordDisbursementCommand command, CancellationToken cancellationToken)
    {
        var disbursement = await trancheRepository.GetByIdAsync(command.Request.DisbursementId, command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Disbursement {command.Request.DisbursementId} not found for mortgage {command.MortgageId}.");

        if (disbursement.DisbursementDate.HasValue)
        {
            throw new InvalidOperationException($"Disbursement {disbursement.Id} has already been recorded as disbursed on {disbursement.DisbursementDate:yyyy-MM-dd}.");
        }

        var disbursementDate = DateTime.SpecifyKind(command.Request.DisbursementDate, DateTimeKind.Utc);
        disbursement.DisbursementDate = disbursementDate;
        await trancheRepository.UpdateAsync(disbursement, cancellationToken);
        await mortgageScheduleRebuildService.RebuildAsync(command.MortgageId, command.UserId, cancellationToken);

        logger.LogInformation(
            "Recorded disbursement {DisbursementId} of {Amount} for mortgage {MortgageId} on {Date}",
            disbursement.Id, disbursement.Amount, command.MortgageId, disbursementDate);
    }
}
