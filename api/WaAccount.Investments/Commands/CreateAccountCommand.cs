using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record CreateAccountCommand(string UserId, CreateAccountRequest Request) : IRequest<int>;

public class CreateAccountCommandHandler(IRetirementAccountRepository repository, ILogger<CreateAccountCommandHandler> logger) : IRequestHandler<CreateAccountCommand, int>
{
    public async Task<int> Handle(CreateAccountCommand command, CancellationToken cancellationToken)
    {
        var account = new RetirementAccount
        {
            UserId = command.UserId,
            Name = command.Request.Name,
            Description = command.Request.Description,
            Currency = command.Request.Currency,
            AccountType = command.Request.AccountType,
            LiquidityType = command.Request.LiquidityType,
            SortOrder = command.Request.SortOrder,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await repository.AddAsync(account, cancellationToken);

        logger.LogInformation("Created retirement account {AccountId} '{Name}' for user {UserId}", saved.Id, saved.Name, command.UserId);

        return saved.Id;
    }
}
