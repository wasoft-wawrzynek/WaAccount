using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record UpdateAccountCommand(string UserId, int AccountId, UpdateAccountRequest Request) : IRequest;

public class UpdateAccountCommandHandler(IRetirementAccountRepository repository, ILogger<UpdateAccountCommandHandler> logger) : IRequestHandler<UpdateAccountCommand>
{
    public async Task Handle(UpdateAccountCommand command, CancellationToken cancellationToken)
    {
        var account = await repository.GetByIdAsync(command.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.AccountId} not found.");

        account.Name = command.Request.Name;
        account.Description = command.Request.Description;
        account.Currency = command.Request.Currency;
        account.AccountType = command.Request.AccountType;
        account.LiquidityType = command.Request.LiquidityType;
        account.IsActive = command.Request.IsActive;
        account.SortOrder = command.Request.SortOrder;

        await repository.UpdateAsync(account, cancellationToken);

        logger.LogInformation("Updated account {AccountId} for user {UserId}", command.AccountId, command.UserId);
    }
}
