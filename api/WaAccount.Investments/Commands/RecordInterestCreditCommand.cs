using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record RecordInterestCreditCommand(string UserId, int AccountId, RecordInterestCreditRequest Request) : IRequest<int>;

public class RecordInterestCreditCommandHandler(IRetirementAccountRepository accountRepository, IRetirementTransactionRepository transactionRepository, ILogger<RecordInterestCreditCommandHandler> logger) : IRequestHandler<RecordInterestCreditCommand, int>
{
    public async Task<int> Handle(RecordInterestCreditCommand command, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(command.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.AccountId} not found.");

        var transaction = new RetirementTransaction
        {
            UserId = command.UserId,
            Date = command.Request.Date,
            TransactionType = TransactionType.InterestCredit,
            AccountId = account.Id,
            AmountPln = command.Request.AmountPln,
            AmountForeign = command.Request.AmountForeign,
            Note = command.Request.Note,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await transactionRepository.AddAsync(transaction, cancellationToken);
        logger.LogInformation("Recorded interest credit of {AmountPln} PLN to account {AccountId}", command.Request.AmountPln, command.AccountId);
        return saved.Id;
    }
}
