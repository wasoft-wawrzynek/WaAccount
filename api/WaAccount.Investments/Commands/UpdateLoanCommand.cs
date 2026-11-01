using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record UpdateLoanCommand(int LoanId, string UserId, UpdateLoanRequest Request) : IRequest;

public class UpdateLoanCommandHandler(IInvestmentAccountRepository accountRepository, ILogger<UpdateLoanCommandHandler> logger) : IRequestHandler<UpdateLoanCommand>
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

        var loan = await accountRepository.GetByIdAsync(command.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Loan account {command.LoanId} not found.");

        if (loan.Kind != InvestmentAccountKind.Loan)
        {
            throw new InvalidOperationException($"Account {command.LoanId} is not a loan account.");
        }

        loan.Name = InvestmentAccountRules.NormalizeName(command.Request.Name);
        loan.Purpose = InvestmentAccountRules.NormalizePurpose(command.Request.Purpose);
        loan.UpdatedAt = DateTime.UtcNow;

        await accountRepository.UpdateAsync(loan, cancellationToken);
        logger.LogInformation("Updated loan account {LoanId} for user {UserId}.", command.LoanId, command.UserId);
    }
}
