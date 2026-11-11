using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record UpdateLoanCommand(int LoanId, string UserId, UpdateLoanRequest Request) : IRequest;

public class UpdateLoanCommandHandler(ILoanRepository loanRepository, IAccountRepository accountRepository, ILogger<UpdateLoanCommandHandler> logger) : IRequestHandler<UpdateLoanCommand>
{
    public async Task Handle(UpdateLoanCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        if (string.IsNullOrWhiteSpace(command.Request.Name))
        {
            throw new InvalidOperationException("Loan name is required.");
        }

        var loan = await loanRepository.GetByIdAsync(command.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Loan {command.LoanId} not found.");

        var account = await accountRepository.GetByIdAsync(loan.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Loan account {loan.AccountId} not found.");

        var normalizedName = AccountRules.NormalizeName(command.Request.Name);
        var normalizedDescription = AccountRules.NormalizePurpose(command.Request.Purpose);

        loan.Name = normalizedName;
        loan.Description = normalizedDescription;

        account.Name = normalizedName;
        account.Description = normalizedDescription;

        await loanRepository.UpdateAsync(loan, cancellationToken);
        await accountRepository.UpdateAsync(account, cancellationToken);
        logger.LogInformation("Updated loan {LoanId} for user {UserId}.", command.LoanId, command.UserId);
    }
}
