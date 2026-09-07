using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record ReorderAccountsCommand(string UserId, ReorderAccountsRequest Request) : IRequest;

public class ReorderAccountsCommandHandler(IRetirementAccountRepository accountRepository)
    : IRequestHandler<ReorderAccountsCommand>
{
    public async Task Handle(ReorderAccountsCommand command, CancellationToken cancellationToken)
    {
        var accounts = await accountRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        var accountMap = accounts.ToDictionary(a => a.Id);

        int order = 0;
        foreach (var id in command.Request.OrderedIds)
        {
            if (accountMap.TryGetValue(id, out var account))
            {
                account.SortOrder = order++;
                await accountRepository.UpdateAsync(account, cancellationToken);
            }
        }
    }
}
