using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Commands;

public record CreateMortgageCommand(string UserId, CreateMortgageRequest Request) : IRequest<int>;

public class CreateMortgageCommandHandler(
    IMortgageRepository mortgageRepository,
    ILogger<CreateMortgageCommandHandler> logger) : IRequestHandler<CreateMortgageCommand, int>
{
    public async Task<int> Handle(CreateMortgageCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        var mortgage = new Database.Models.Mortgage
        {
            UserId = command.UserId,
            Name = request.Name,
            TotalInstallments = request.TotalInstallments,
            GracePeriodMonths = request.GracePeriodMonths,
            WiborFrequency = request.WiborFrequency,
            BankMargin = request.BankMargin,
            InstallmentDay = request.InstallmentDay,
            LoanStartDate = DateTime.SpecifyKind(request.LoanStartDate, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
            InterestRateChanges =
            [
                new Database.Models.InterestRateChange
                {
                    NewWiborRate = request.InitialWiborRate,
                    EffectiveDate = DateTime.SpecifyKind(request.LoanStartDate, DateTimeKind.Utc),
                    CreatedAt = DateTime.UtcNow
                }
            ],
            Tranches = request.Disbursements.Select(t => new MortgageTranche
            {
                Amount = t.Amount,
                CreatedAt = DateTime.UtcNow
            }).ToList()
        };

        var savedMortgage = await mortgageRepository.AddAsync(mortgage, cancellationToken);

        logger.LogInformation("Created mortgage {MortgageId} with {DisbursementCount} pending disbursements for user {UserId}",
            savedMortgage.Id, savedMortgage.Tranches.Count, command.UserId);

        return savedMortgage.Id;
    }
}
