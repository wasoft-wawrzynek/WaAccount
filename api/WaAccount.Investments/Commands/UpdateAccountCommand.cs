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

        var updated = account with
        {
            Name = command.Request.Name,
            Description = command.Request.Description,
            Currency = command.Request.Currency,
            AccountType = command.Request.AccountType,
            LiquidityType = command.Request.LiquidityType,
            IsActive = command.Request.IsActive,
            SortOrder = command.Request.SortOrder
        };

        await repository.UpdateAsync(updated, cancellationToken);

        logger.LogInformation("Updated account {AccountId} for user {UserId}", command.AccountId, command.UserId);
    }
}
