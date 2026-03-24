using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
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

        var scenario = new MortgageScenario
        {
            MortgageId = command.MortgageId,
            Name = command.Request.Name,
            Disbursements = command.Request.TrancheIds.Select(id => new MortgageScenarioDisbursement { TrancheId = id }).ToList(),
            Overpayments = command.Request.OverpaymentIds.Select(id => new MortgageScenarioOverpayment { OverpaymentId = id }).ToList()
        };

        var created = await scenarioRepository.AddAsync(scenario, cancellationToken);

        logger.LogInformation("Created scenario {ScenarioId} for mortgage {MortgageId}", created.Id, command.MortgageId);

        return created.Id;
    }
}
