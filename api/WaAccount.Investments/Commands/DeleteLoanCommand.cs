using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Commands;

public record DeleteLoanCommand(int LoanId, string UserId) : IRequest;

public class DeleteLoanCommandHandler(IInvestmentAccountRepository accountRepository, IInvestmentOperationRepository operationRepository, ILogger<DeleteLoanCommandHandler> logger) : IRequestHandler<DeleteLoanCommand>
{
    public async Task Handle(DeleteLoanCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var loan = await accountRepository.GetByIdAsync(command.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Loan account {command.LoanId} not found.");

        if (loan.Kind != InvestmentAccountKind.Loan)
        {
            throw new InvalidOperationException($"Account {command.LoanId} is not a loan account.");
        }

        var loanOperations = await operationRepository.GetByAccountIdAsync(command.UserId, command.LoanId, cancellationToken);
        if (loanOperations.Count > 0)
        {
            throw new InvalidOperationException("Loan account cannot be deleted while it still contains operations.");
        }

        loan.IsArchived = true;
        loan.UpdatedAt = DateTime.UtcNow;
        await accountRepository.UpdateAsync(loan, cancellationToken);
        logger.LogInformation("Archived loan account {LoanId} for user {UserId}.", command.LoanId, command.UserId);
    }
}
