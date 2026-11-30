using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Commands;

public record DeleteLoanCommand(int LoanId, string UserId) : IRequest;

public class DeleteLoanCommandHandler(ILoanRepository loanRepository, IAccountRepository accountRepository, IOperationRepository operationRepository, ILogger<DeleteLoanCommandHandler> logger) : IRequestHandler<DeleteLoanCommand>
{
    public async Task Handle(DeleteLoanCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var loan = await loanRepository.GetByIdAsync(command.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Loan {command.LoanId} not found.");

        var account = await accountRepository.GetByIdAsync(loan.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Loan account {loan.AccountId} not found.");

        var loanOperations = await operationRepository.GetByAccountIdAsync(command.UserId, loan.AccountId, cancellationToken);
        if (loanOperations.Count > 0)
        {
            throw new InvalidOperationException("Loan account cannot be deleted while it still contains operations.");
        }

        account.IsActive = false;
        await accountRepository.UpdateAsync(account, cancellationToken);
        logger.LogInformation("Archived loan account {AccountId} for user {UserId}.", account.Id, command.UserId);
    }
}
