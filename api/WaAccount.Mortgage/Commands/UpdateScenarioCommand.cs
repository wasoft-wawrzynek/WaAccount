using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Commands;

public record UpdateScenarioCommand(int MortgageId, string UserId, int ScenarioId, UpdateScenarioRequest Request) : IRequest;

public class UpdateScenarioCommandHandler(
    IMortgageRepository mortgageRepository,
    IScenarioRepository scenarioRepository,
    ILogger<UpdateScenarioCommandHandler> logger) : IRequestHandler<UpdateScenarioCommand>
{
    public async Task Handle(UpdateScenarioCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        _ = await scenarioRepository.GetByIdAsync(command.ScenarioId, command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Scenario {command.ScenarioId} not found for mortgage {command.MortgageId}.");

        if (command.Request.TrancheIds.Count == 0)
        {
            throw new InvalidOperationException("At least one disbursement must be selected for a scenario.");
        }

        var validTrancheIds = mortgage.Tranches.Select(t => t.Id).ToHashSet();
        foreach (var trancheId in command.Request.TrancheIds)
        {
            if (!validTrancheIds.Contains(trancheId))
            {
                throw new InvalidOperationException($"Tranche {trancheId} does not belong to mortgage {command.MortgageId}.");
            }
        }

        var validOverpaymentIds = mortgage.Overpayments.Select(o => o.Id).ToHashSet();
        foreach (var overpaymentId in command.Request.OverpaymentIds)
        {
            if (!validOverpaymentIds.Contains(overpaymentId))
            {
                throw new InvalidOperationException($"Overpayment {overpaymentId} does not belong to mortgage {command.MortgageId}.");
            }
        }

        var updatedScenario = new MortgageScenario
        {
            Id = command.ScenarioId,
            MortgageId = command.MortgageId,
            Name = command.Request.Name,
            Disbursements = command.Request.TrancheIds.Select(id => new MortgageScenarioDisbursement { ScenarioId = command.ScenarioId, TrancheId = id }).ToList(),
            Overpayments = command.Request.OverpaymentIds.Select(id => new MortgageScenarioOverpayment { ScenarioId = command.ScenarioId, OverpaymentId = id }).ToList()
        };

        await scenarioRepository.UpdateAsync(updatedScenario, cancellationToken);

        logger.LogInformation("Updated scenario {ScenarioId} for mortgage {MortgageId}", command.ScenarioId, command.MortgageId);
    }
}
