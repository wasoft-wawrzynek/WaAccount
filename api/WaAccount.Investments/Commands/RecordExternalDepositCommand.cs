using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record RecordExternalDepositCommand(string UserId, RecordExternalDepositRequest Request) : IRequest<int>;

public class RecordExternalDepositCommandHandler(IRetirementAccountRepository accountRepository, IRetirementTransactionRepository transactionRepository, ILogger<RecordExternalDepositCommandHandler> logger) : IRequestHandler<RecordExternalDepositCommand, int>
{
    public async Task<int> Handle(RecordExternalDepositCommand command, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(command.Request.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.Request.AccountId} not found.");

        var transaction = new RetirementTransaction
        {
            UserId = command.UserId,
            Date = command.Request.Date,
            TransactionType = TransactionType.ExternalDeposit,
            AccountId = account.Id,
            AmountPln = command.Request.AmountPln,
            Note = command.Request.Note,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await transactionRepository.AddAsync(transaction, cancellationToken);
        logger.LogInformation("Recorded external deposit of {AmountPln} PLN to account {AccountId}", command.Request.AmountPln, command.Request.AccountId);
        return saved.Id;
    }
}
