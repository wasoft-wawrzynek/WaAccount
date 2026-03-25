using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Commands;

public record DeleteScenarioCommand(int MortgageId, int ScenarioId, string UserId) : IRequest;

public class DeleteScenarioCommandHandler(
    IMortgageRepository mortgageRepository,
    IScenarioRepository scenarioRepository,
    ILogger<DeleteScenarioCommandHandler> logger) : IRequestHandler<DeleteScenarioCommand>
{
    public async Task Handle(DeleteScenarioCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        await scenarioRepository.DeleteAlternativeScenarioAsync(command.ScenarioId, mortgage.Id, cancellationToken);

        logger.LogInformation("Deleted alternative scenario {ScenarioId} for mortgage {MortgageId}", command.ScenarioId, command.MortgageId);
    }
}
