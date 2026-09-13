using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record RecordLoanWithdrawalCommand(string UserId, RecordLoanWithdrawalRequest Request) : IRequest<int>;

public class RecordLoanWithdrawalCommandHandler(
    IRetirementAccountRepository accountRepository,
    IRetirementTransactionRepository transactionRepository,
    ISelfLoanRepository loanRepository,
    ILogger<RecordLoanWithdrawalCommandHandler> logger) : IRequestHandler<RecordLoanWithdrawalCommand, int>
{
    public async Task<int> Handle(RecordLoanWithdrawalCommand command, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(command.Request.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.Request.AccountId} not found.");

        var loan = await loanRepository.GetByIdAsync(command.Request.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Self-loan {command.Request.LoanId} not found.");

        // Record as external withdrawal on the account, linked to the loan
        var accountTx = new RetirementTransaction
        {
            UserId = command.UserId,
            Date = command.Request.Date,
            TransactionType = TransactionType.ExternalWithdrawal,
            AccountId = account.Id,
            AmountPln = command.Request.AmountPln,
            SelfLoanId = loan.Id,
            Note = command.Request.Note,
            CreatedAt = DateTime.UtcNow
        };
        var saved = await transactionRepository.AddAsync(accountTx, cancellationToken);

        // Record positive transaction on the loan (withdrawal increases the balance)
        var loanTx = new Database.Models.SelfLoanTransaction
        {
            SelfLoanId = loan.Id,
            Date = command.Request.Date,
            Amount = Math.Abs(command.Request.AmountPln),
            Note = command.Request.Note,
            CreatedAt = DateTime.UtcNow
        };
        await loanRepository.AddTransactionAsync(loanTx, cancellationToken);

        logger.LogInformation("Recorded loan withdrawal of {Amount} PLN: account {AccountId}, loan {LoanId}", command.Request.AmountPln, command.Request.AccountId, command.Request.LoanId);
        return saved.Id;
    }
}
