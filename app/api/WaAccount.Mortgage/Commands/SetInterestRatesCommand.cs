using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record SetInterestRatesCommand(int MortgageId, string UserId, SetInterestRatesRequest Request) : IRequest;

public class SetInterestRatesCommandHandler(
    IMortgageProjectionService mortgageProjectionService,
    ILogger<SetInterestRatesCommandHandler> logger) : IRequestHandler<SetInterestRatesCommand>
{
    public async Task Handle(SetInterestRatesCommand command, CancellationToken cancellationToken)
    {
        var snapshot = await mortgageProjectionService.LoadSnapshotAsync(command.MortgageId, command.UserId, cancellationToken);
        snapshot.ReplaceInterestRates(command.Request.FirstRateDate, command.Request.Rates);

        var projection = mortgageProjectionService.Calculate(snapshot);
        await mortgageProjectionService.PersistAsync(snapshot, projection, cancellationToken);

        logger.LogInformation(
            "Set {RateCount} interest rate changes for mortgage {MortgageId}, first date: {FirstRateDate}",
            command.Request.Rates.Count,
            command.MortgageId,
            command.Request.FirstRateDate);
    }
}
