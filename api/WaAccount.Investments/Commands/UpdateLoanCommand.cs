using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record UpdateLoanCommand(int LoanId, string UserId, UpdateLoanRequest Request) : IRequest;

public class UpdateLoanCommandHandler(ILoanRepository loanRepository, ILogger<UpdateLoanCommandHandler> logger) : IRequestHandler<UpdateLoanCommand>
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

        // The loan is loaded with its Account (already scoped to the user), so both are updated
        // through the same graph and persisted in a single SaveChanges.
        var loan = await loanRepository.GetByIdAsync(command.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Loan {command.LoanId} not found.");

        var normalizedName = AccountRules.NormalizeName(command.Request.Name);
        var normalizedDescription = AccountRules.NormalizePurpose(command.Request.Purpose);

        loan.Name = normalizedName;
        loan.Description = normalizedDescription;

        loan.Account.Name = normalizedName;
        loan.Account.Description = normalizedDescription;

        await loanRepository.UpdateAsync(loan, cancellationToken);
        logger.LogInformation("Updated loan {LoanId} for user {UserId}.", command.LoanId, command.UserId);
    }
}
