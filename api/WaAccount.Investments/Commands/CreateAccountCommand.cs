using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateAccountCommand(string UserId, string? UserName, string? IdentityProvider, CreateAccountRequest Request) : IRequest<int>;

public class CreateAccountCommandHandler(IUserRepository userRepository, IAccountRepository accountRepository, ICurrencyRepository currencyRepository, ILogger<CreateAccountCommandHandler> logger) : IRequestHandler<CreateAccountCommand, int>
{
    public async Task<int> Handle(CreateAccountCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        // Accounts.CurrencyCode is a FK to Currencies; check up front so an unknown code is a 400, not a DB error.
        var currencyCode = AccountRules.NormalizeCurrencyCode(command.Request.CurrencyCode);
        var supportedCodes = (await currencyRepository.GetAllAsync(cancellationToken)).Select(item => item.Code).ToList();
        if (!supportedCodes.Contains(currencyCode, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Currency {currencyCode} is not supported. Supported currencies: {string.Join(", ", supportedCodes)}.");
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
        var account = new Account
        {
            UserId = command.UserId,
            Name = AccountRules.NormalizeName(command.Request.Name),
            Description = AccountRules.NormalizePurpose(command.Request.Purpose),
            CurrencyCode = currencyCode,
            AccountType = command.Request.Kind.ToDomain(),
            Liquidity = command.Request.Liquidity.ToDomain(),
            IsActive = true,
            CreatedAt = now
        };

        var saved = await accountRepository.AddAsync(account, cancellationToken);
        logger.LogInformation("Created investment account {AccountId} for user {UserId}.", saved.Id, command.UserId);

        return saved.Id;
    }
}
