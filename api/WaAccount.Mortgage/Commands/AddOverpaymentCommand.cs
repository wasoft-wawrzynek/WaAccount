using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record AddOverpaymentCommand(int MortgageId, string UserId, AddOverpaymentRequest Request) : IRequest;

public class AddOverpaymentCommandHandler(
    IMortgageRepository mortgageRepository,
    IOverpaymentRepository overpaymentRepository,
    IScheduleRebuildService mortgageScheduleRebuildService,
    ILogger<AddOverpaymentCommandHandler> logger) : IRequestHandler<AddOverpaymentCommand>
{
    public async Task Handle(AddOverpaymentCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        if (command.Request.Amount <= 0)
        {
            throw new InvalidOperationException("Overpayment amount must be positive.");
        }

        var overpaymentDate = DateTime.SpecifyKind(command.Request.PaymentDate, DateTimeKind.Utc);

        var overpayment = new Database.Models.Overpayment
        {
            MortgageId = command.MortgageId,
            Amount = command.Request.Amount,
            PaymentDate = overpaymentDate,
            // TODO: ScheduleGenerator does not currently expose this information, so we set it to 0. In the future, we may want to calculate the actual interest accrued up to the payment date and the resulting principal reduction.
            AccruedInterest = 0m,
            PrincipalReduction = 0m,
            CreatedAt = DateTime.UtcNow
        };

        await overpaymentRepository.AddAsync(overpayment, cancellationToken);
        await mortgageScheduleRebuildService.RebuildAsync(command.MortgageId, command.UserId, cancellationToken);

        logger.LogInformation("Added overpayment of {Amount} to mortgage {MortgageId}",
            command.Request.Amount, command.MortgageId);
    }
}
