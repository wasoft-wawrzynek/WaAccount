using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Commands;

public record DeleteLoanCommand(int LoanId, string UserId) : IRequest;

public class DeleteLoanCommandHandler(ILoanRepository loanRepository, IInvestmentOperationRepository operationRepository, ILogger<DeleteLoanCommandHandler> logger) : IRequestHandler<DeleteLoanCommand>
{
    public async Task Handle(DeleteLoanCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var loan = await loanRepository.GetByIdAsync(command.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Loan {command.LoanId} not found.");

        var loanOperations = await operationRepository.GetByLoanIdAsync(command.UserId, command.LoanId, cancellationToken);
        if (loanOperations.Count > 0)
        {
            throw new InvalidOperationException("Loan cannot be deleted while it still contains operations. Delete loan operations first.");
        }

        await loanRepository.DeleteAsync(loan, cancellationToken);
        logger.LogInformation("Deleted investment loan {LoanId} for user {UserId}.", command.LoanId, command.UserId);
    }
}
