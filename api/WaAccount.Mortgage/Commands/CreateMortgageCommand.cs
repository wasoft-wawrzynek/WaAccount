using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Commands;

public record CreateMortgageCommand(string UserId, string? UserEmail, string? IdentityProvider, CreateMortgageRequest Request) : IRequest<int>;

public class CreateMortgageCommandHandler(IMortgageRepository mortgageRepository, IUserRepository userRepository, ILogger<CreateMortgageCommandHandler> logger) : IRequestHandler<CreateMortgageCommand, int>
{
    public async Task<int> Handle(CreateMortgageCommand command, CancellationToken cancellationToken)
    {
        await EnsureUserExistsAsync(command.UserId, command.UserEmail ?? string.Empty, command.IdentityProvider ?? string.Empty, cancellationToken);

        var mortgage = new Database.Models.Mortgage
        {
            UserId = command.UserId,
            Name = command.Request.Name,
            TotalInstallments = command.Request.TotalInstallments,
            GracePeriodMonths = command.Request.GracePeriodMonths,
            WiborFrequency = command.Request.WiborFrequency,
            BankMargin = command.Request.BankMargin,
            InstallmentDay = command.Request.InstallmentDay,
            CreatedAt = DateTime.UtcNow,
            Disbursements = command.Request.Disbursements.Select(t => new Database.Models.Disbursement
            {
                Amount = t.Amount,
                CreatedAt = DateTime.UtcNow
            }).ToList()
        };

        var savedMortgage = await mortgageRepository.AddAsync(mortgage, cancellationToken);

        logger.LogInformation("Created mortgage {MortgageId} with {DisbursementCount} pending disbursements for user {UserId}",
            savedMortgage.Id, savedMortgage.Disbursements.Count, command.UserId);

        return savedMortgage.Id;
    }

    private async Task EnsureUserExistsAsync(string userId, string userEmail, string identityProvider, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            await userRepository.AddAsync(userId, userEmail, identityProvider, cancellationToken);
        }
    }
}
