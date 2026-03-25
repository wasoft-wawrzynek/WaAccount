using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Commands;

public record CreateScenarioCommand(int MortgageId, string UserId, CreateScenarioRequest Request) : IRequest<int>;

public class CreateScenarioCommandHandler(
    IMortgageRepository mortgageRepository,
    IScenarioRepository scenarioRepository,
    ILogger<CreateScenarioCommandHandler> logger) : IRequestHandler<CreateScenarioCommand, int>
{
    public async Task<int> Handle(CreateScenarioCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        if (command.Request.DisbursementIds.Count == 0)
        {
            throw new InvalidOperationException("At least one disbursement must be selected for an alternative scenario.");
        }

        var scenario = await scenarioRepository.CreateAlternativeScenarioAsync(
            mortgage.Id,
            command.Request.Name,
            command.Request.DisbursementIds,
            command.Request.OverpaymentIds,
            cancellationToken);

        logger.LogInformation("Created alternative scenario {ScenarioId} '{Name}' for mortgage {MortgageId}", scenario.Id, scenario.Name, command.MortgageId);
        return scenario.Id;
    }
}
