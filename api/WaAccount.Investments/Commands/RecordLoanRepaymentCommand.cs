using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record RecordLoanRepaymentCommand(string UserId, RecordLoanRepaymentRequest Request) : IRequest<int>;

public class RecordLoanRepaymentCommandHandler(
    IRetirementAccountRepository accountRepository,
    IRetirementTransactionRepository transactionRepository,
    ISelfLoanRepository loanRepository,
    ILogger<RecordLoanRepaymentCommandHandler> logger) : IRequestHandler<RecordLoanRepaymentCommand, int>
{
    public async Task<int> Handle(RecordLoanRepaymentCommand command, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(command.Request.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.Request.AccountId} not found.");

        var loan = await loanRepository.GetByIdAsync(command.Request.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Self-loan {command.Request.LoanId} not found.");

        // Record as external deposit on the account, linked to the loan
        var accountTx = new RetirementTransaction
        {
            UserId = command.UserId,
            Date = command.Request.Date,
            TransactionType = TransactionType.ExternalDeposit,
            AccountId = account.Id,
            AmountPln = command.Request.AmountPln,
            SelfLoanId = loan.Id,
            Note = command.Request.Note,
            CreatedAt = DateTime.UtcNow
        };
        var saved = await transactionRepository.AddAsync(accountTx, cancellationToken);

        // Record negative transaction on the loan (repayment reduces the balance)
        var loanTx = new Database.Models.SelfLoanTransaction
        {
            SelfLoanId = loan.Id,
            Date = command.Request.Date,
            Amount = -Math.Abs(command.Request.AmountPln),
            Note = command.Request.Note,
            CreatedAt = DateTime.UtcNow
        };
        await loanRepository.AddTransactionAsync(loanTx, cancellationToken);

        logger.LogInformation("Recorded loan repayment of {Amount} PLN: account {AccountId}, loan {LoanId}", command.Request.AmountPln, command.Request.AccountId, command.Request.LoanId);
        return saved.Id;
    }
}
