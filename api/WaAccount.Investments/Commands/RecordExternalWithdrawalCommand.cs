using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record RecordExternalWithdrawalCommand(string UserId, RecordExternalWithdrawalRequest Request) : IRequest<int>;

public class RecordExternalWithdrawalCommandHandler(IRetirementAccountRepository accountRepository, IRetirementTransactionRepository transactionRepository, ILogger<RecordExternalWithdrawalCommandHandler> logger) : IRequestHandler<RecordExternalWithdrawalCommand, int>
{
    public async Task<int> Handle(RecordExternalWithdrawalCommand command, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(command.Request.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.Request.AccountId} not found.");

        var transaction = new RetirementTransaction
        {
            UserId = command.UserId,
            Date = command.Request.Date,
            TransactionType = TransactionType.ExternalWithdrawal,
            AccountId = account.Id,
            AmountPln = command.Request.AmountPln,
            Note = command.Request.Note,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await transactionRepository.AddAsync(transaction, cancellationToken);
        logger.LogInformation("Recorded external withdrawal of {AmountPln} PLN from account {AccountId}", command.Request.AmountPln, command.Request.AccountId);
        return saved.Id;
    }
}
