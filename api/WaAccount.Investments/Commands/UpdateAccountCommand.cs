using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record UpdateAccountCommand(int AccountId, string UserId, UpdateAccountRequest Request) : IRequest;

public class UpdateAccountCommandHandler(IAccountRepository accountRepository, ILogger<UpdateAccountCommandHandler> logger) : IRequestHandler<UpdateAccountCommand>
{
    public async Task Handle(UpdateAccountCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var account = await accountRepository.GetByIdAsync(command.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.AccountId} not found.");

        var requestedCurrencyCode = AccountRules.NormalizeCurrencyCode(command.Request.CurrencyCode);
        if (!string.Equals(account.CurrencyCode, requestedCurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("CurrencyCode cannot be changed after account creation.");
        }

        var requestedType = command.Request.Kind.ToDomain();
        if (account.AccountType == AccountType.Loan || requestedType == AccountType.Loan)
        {
            if (account.AccountType != requestedType)
            {
                throw new InvalidOperationException("AccountType=Loan cannot be assigned or removed through account update.");
            }
        }

        account.Name = AccountRules.NormalizeName(command.Request.Name);
        account.Description = AccountRules.NormalizePurpose(command.Request.Purpose);
        account.AccountType = requestedType;
        account.Liquidity = command.Request.Liquidity.ToDomain();

        await accountRepository.UpdateAsync(account, cancellationToken);
        logger.LogInformation("Updated investment account {AccountId} for user {UserId}.", command.AccountId, command.UserId);
    }
}
