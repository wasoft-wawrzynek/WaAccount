using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateAccountCommand(string UserId, string? UserName, string? IdentityProvider, CreateAccountRequest Request) : IRequest<int>;

public class CreateAccountCommandHandler(IUserRepository userRepository, IInvestmentAccountRepository accountRepository, ILogger<CreateAccountCommandHandler> logger) : IRequestHandler<CreateAccountCommand, int>
{
    public async Task<int> Handle(CreateAccountCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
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
        var account = new InvestmentAccount
        {
            UserId = command.UserId,
            Name = InvestmentAccountRules.NormalizeName(command.Request.Name),
            Purpose = InvestmentAccountRules.NormalizePurpose(command.Request.Purpose),
            CurrencyCode = InvestmentAccountRules.NormalizeCurrencyCode(command.Request.CurrencyCode),
            Kind = InvestmentAccountRules.ParseKind(command.Request.Kind),
            Liquidity = InvestmentAccountRules.ParseLiquidity(command.Request.Liquidity),
            IsArchived = false,
            CreatedAt = now,
            UpdatedAt = now
        };

        var saved = await accountRepository.AddAsync(account, cancellationToken);
        logger.LogInformation("Created investment account {AccountId} for user {UserId}.", saved.Id, command.UserId);

        return saved.Id;
    }
}
