using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateLoanCommand(string UserId, string? UserName, string? IdentityProvider, CreateLoanRequest Request) : IRequest<int>;

public class CreateLoanCommandHandler(IUserRepository userRepository, IInvestmentAccountRepository accountRepository, ILogger<CreateLoanCommandHandler> logger) : IRequestHandler<CreateLoanCommand, int>
{
    public async Task<int> Handle(CreateLoanCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        if (string.IsNullOrWhiteSpace(command.Request.Name))
        {
            throw new InvalidOperationException("Loan name is required.");
        }

        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            await userRepository.AddAsync(
                command.UserId,
                string.IsNullOrWhiteSpace(command.UserName) ? command.UserId : command.UserName,
                string.IsNullOrWhiteSpace(command.IdentityProvider) ? "unknown" : command.IdentityProvider,
                cancellationToken);
        }

        var now = DateTime.UtcNow;
        var loanAccount = new InvestmentAccount
        {
            UserId = command.UserId,
            Name = InvestmentAccountRules.NormalizeName(command.Request.Name),
            Purpose = InvestmentAccountRules.NormalizePurpose(command.Request.Purpose),
            CurrencyCode = InvestmentsCurrency.MainCurrencyCode,
            Kind = InvestmentAccountKind.Loan,
            Liquidity = InvestmentAccountLiquidity.Delayed,
            IsArchived = false,
            CreatedAt = now,
            UpdatedAt = now
        };

        var saved = await accountRepository.AddAsync(loanAccount, cancellationToken);

        logger.LogInformation("Created loan account {AccountId} for user {UserId}.", saved.Id, command.UserId);
        return saved.Id;
    }
}
