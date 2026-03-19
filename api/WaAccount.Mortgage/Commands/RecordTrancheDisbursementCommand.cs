using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record RecordTrancheDisbursementCommand(int MortgageId, string UserId, RecordTrancheDisbursementRequest Request) : IRequest;

public class RecordTrancheDisbursementCommandHandler(
    ITrancheRepository trancheRepository,
    IScheduleRebuildService mortgageScheduleRebuildService,
    ILogger<RecordTrancheDisbursementCommandHandler> logger) : IRequestHandler<RecordTrancheDisbursementCommand>
{
    public async Task Handle(RecordTrancheDisbursementCommand command, CancellationToken cancellationToken)
    {
        var tranche = await trancheRepository.GetByIdAsync(command.Request.TrancheId, command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Tranche {command.Request.TrancheId} not found for mortgage {command.MortgageId}.");

        if (tranche.DisbursementDate.HasValue)
        {
            throw new InvalidOperationException($"Tranche {tranche.Id} has already been recorded as disbursed on {tranche.DisbursementDate:yyyy-MM-dd}.");
        }

        var disbursementDate = DateTime.SpecifyKind(command.Request.DisbursementDate, DateTimeKind.Utc);
        tranche.DisbursementDate = disbursementDate;
        await trancheRepository.UpdateAsync(tranche, cancellationToken);
        await mortgageScheduleRebuildService.RebuildAsync(command.MortgageId, command.UserId, cancellationToken);

        logger.LogInformation(
            "Recorded tranche {TrancheId} disbursement of {Amount} for mortgage {MortgageId} on {Date}",
            tranche.Id, tranche.Amount, command.MortgageId, disbursementDate);
    }
}
