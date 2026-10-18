using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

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

        var loan = await loanRepository.GetByIdAsync(command.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Loan {command.LoanId} not found.");

        loan.Name = command.Request.Name.Trim();
        loan.Purpose = command.Request.Purpose?.Trim() ?? string.Empty;
        loan.UpdatedAt = DateTime.UtcNow;

        await loanRepository.UpdateAsync(loan, cancellationToken);
        logger.LogInformation("Updated investment loan {LoanId} for user {UserId}.", command.LoanId, command.UserId);
    }
}
