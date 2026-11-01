using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record UpdateAccountCommand(int AccountId, string UserId, UpdateAccountRequest Request) : IRequest;

public class UpdateAccountCommandHandler(IInvestmentAccountRepository accountRepository, ILogger<UpdateAccountCommandHandler> logger) : IRequestHandler<UpdateAccountCommand>
{
    public async Task Handle(UpdateAccountCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var account = await accountRepository.GetByIdAsync(command.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.AccountId} not found.");

        account.Name = InvestmentAccountRules.NormalizeName(command.Request.Name);
        account.Purpose = InvestmentAccountRules.NormalizePurpose(command.Request.Purpose);
        account.CurrencyCode = InvestmentAccountRules.NormalizeCurrencyCode(command.Request.CurrencyCode);
        account.Kind = InvestmentAccountRules.ParseKind(command.Request.Kind);
        account.Liquidity = InvestmentAccountRules.ParseLiquidity(command.Request.Liquidity);
        account.UpdatedAt = DateTime.UtcNow;

        await accountRepository.UpdateAsync(account, cancellationToken);
        logger.LogInformation("Updated investment account {AccountId} for user {UserId}.", command.AccountId, command.UserId);
    }
}
