using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record UpdateOverpaymentCommand(int MortgageId, string UserId, int OverpaymentId, UpdateOverpaymentRequest Request) : IRequest;

public class UpdateOverpaymentCommandHandler(
    IMortgageRepository mortgageRepository,
    IOverpaymentRepository overpaymentRepository,
    IScheduleRebuildService mortgageScheduleRebuildService,
    ILogger<UpdateOverpaymentCommandHandler> logger) : IRequestHandler<UpdateOverpaymentCommand>
{
    public async Task Handle(UpdateOverpaymentCommand command, CancellationToken cancellationToken)
    {
        _ = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        if (command.Request.Amount <= 0)
        {
            throw new InvalidOperationException("Overpayment amount must be positive.");
        }

        var overpayment = await overpaymentRepository.GetByIdAsync(command.OverpaymentId, command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Overpayment {command.OverpaymentId} not found for mortgage {command.MortgageId}.");

        overpayment.Amount = command.Request.Amount;
        overpayment.PaymentDate = DateTime.SpecifyKind(command.Request.PaymentDate, DateTimeKind.Utc);

        await overpaymentRepository.UpdateAsync(overpayment, cancellationToken);
        await mortgageScheduleRebuildService.RebuildAsync(command.MortgageId, command.UserId, cancellationToken);

        logger.LogInformation("Updated overpayment {OverpaymentId} for mortgage {MortgageId}", command.OverpaymentId, command.MortgageId);
    }
}