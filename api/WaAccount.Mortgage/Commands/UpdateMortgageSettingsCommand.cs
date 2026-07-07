using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Commands;

public record UpdateMortgageSettingsCommand(int MortgageId, string UserId, UpdateMortgageSettingsRequest Request) : IRequest;

public class UpdateMortgageSettingsCommandHandler(
    IMortgageRepository mortgageRepository,
    ILogger<UpdateMortgageSettingsCommandHandler> logger) : IRequestHandler<UpdateMortgageSettingsCommand>
{
    public async Task Handle(UpdateMortgageSettingsCommand command, CancellationToken cancellationToken)
    {
        await mortgageRepository.UpdateSettingsAsync(
            command.MortgageId,
            command.UserId,
            command.Request.TargetMonthlyPayment,
            cancellationToken);

        logger.LogInformation(
            "Updated settings for mortgage {MortgageId}. TargetMonthlyPayment={TargetMonthlyPayment}",
            command.MortgageId,
            command.Request.TargetMonthlyPayment);
    }
}
