using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Commands;

public record UpdateScenarioCommand(int MortgageId, int ScenarioId, string UserId, UpdateScenarioRequest Request) : IRequest;

public class UpdateScenarioCommandHandler(
    IMortgageRepository mortgageRepository,
    IScenarioRepository scenarioRepository,
    ILogger<UpdateScenarioCommandHandler> logger) : IRequestHandler<UpdateScenarioCommand>
{
    public async Task Handle(UpdateScenarioCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        if (command.Request.DisbursementIds.Count == 0)
        {
            throw new InvalidOperationException("At least one disbursement must be selected for an alternative scenario.");
        }

        await scenarioRepository.UpdateAlternativeScenarioAsync(
            command.ScenarioId,
            mortgage.Id,
            command.Request.Name,
            command.Request.DisbursementIds,
            command.Request.OverpaymentIds,
            cancellationToken);

        logger.LogInformation("Updated alternative scenario {ScenarioId} for mortgage {MortgageId}", command.ScenarioId, command.MortgageId);
    }
}
