using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Commands;

public record CapitaliseSelfLoanInterestCommand(string UserId, int LoanId) : IRequest<decimal>;

public class CapitaliseSelfLoanInterestCommandHandler(ISelfLoanRepository repository, ILogger<CapitaliseSelfLoanInterestCommandHandler> logger) : IRequestHandler<CapitaliseSelfLoanInterestCommand, decimal>
{
    public async Task<decimal> Handle(CapitaliseSelfLoanInterestCommand command, CancellationToken cancellationToken)
    {
        var loan = await repository.GetByIdAsync(command.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Self-loan {command.LoanId} not found.");

        var currentBalance = loan.Transactions.Sum(t => t.Amount);
        if (currentBalance <= 0)
        {
            return 0;
        }

        var interest = Math.Round(currentBalance * loan.InterestRatePercent / 100m, 2);

        var transaction = new SelfLoanTransaction
        {
            SelfLoanId = loan.Id,
            Date = DateTime.UtcNow.Date,
            Amount = interest,
            Note = $"Annual interest capitalisation at {loan.InterestRatePercent}%",
            CreatedAt = DateTime.UtcNow
        };

        await repository.AddTransactionAsync(transaction, cancellationToken);
        logger.LogInformation("Capitalised interest of {Interest} PLN for self-loan {LoanId} (rate {Rate}%)", interest, command.LoanId, loan.InterestRatePercent);
        return interest;
    }
}
