using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Domain;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Mappers;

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

        var disbursements = mortgage.Disbursements
            .Where(d => command.Request.DisbursementIds.Contains(d.Id))
            .ToList();

        var overpayments = mortgage.Overpayments
            .Where(o => command.Request.OverpaymentIds.Contains(o.Id))
            .ToList();

        var context = ScheduleContextBuilder.FromDatabase()
            .FromMortgage(mortgage)
            .WithDisbursements(disbursements)
            .WithOverpayments(overpayments)
            .Build();

        var entries = context.Disbursements.Count > 0 && context.InterestRateChanges.Count > 0
            ? new ScheduleGenerator().Generate(context).Entries
                .OrderBy(e => e.InstallmentNumber)
                .Select(e => e.ToDb(mortgage.Id, mortgage.BankMargin))
                .ToList()
            : [];

        var scenario = await scenarioRepository.CreateAsync(
            mortgage.Id,
            command.Request.Name,
            false,
            command.Request.DisbursementIds,
            command.Request.OverpaymentIds,
            entries,
            cancellationToken);

        logger.LogInformation("Created alternative scenario {ScenarioId} '{Name}' for mortgage {MortgageId}", scenario.Id, scenario.Name, command.MortgageId);
        return scenario.Id;
    }
}
