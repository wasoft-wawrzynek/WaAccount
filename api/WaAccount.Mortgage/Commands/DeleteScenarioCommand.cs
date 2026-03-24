using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Commands;

public record DeleteScenarioCommand(int MortgageId, string UserId, int ScenarioId) : IRequest;

public class DeleteScenarioCommandHandler(
    IMortgageRepository mortgageRepository,
    IScenarioRepository scenarioRepository,
    ILogger<DeleteScenarioCommandHandler> logger) : IRequestHandler<DeleteScenarioCommand>
{
    public async Task Handle(DeleteScenarioCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        _ = mortgage;

        var scenario = await scenarioRepository.GetByIdAsync(command.ScenarioId, command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Scenario {command.ScenarioId} not found for mortgage {command.MortgageId}.");

        await scenarioRepository.DeleteAsync(scenario, cancellationToken);

        logger.LogInformation("Deleted scenario {ScenarioId} for mortgage {MortgageId}", command.ScenarioId, command.MortgageId);
    }
}
