using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record RecordSelfLoanWithdrawalCommand(string UserId, int LoanId, RecordSelfLoanWithdrawalRequest Request) : IRequest<int>;

public class RecordSelfLoanWithdrawalCommandHandler(ISelfLoanRepository repository, ILogger<RecordSelfLoanWithdrawalCommandHandler> logger) : IRequestHandler<RecordSelfLoanWithdrawalCommand, int>
{
    public async Task<int> Handle(RecordSelfLoanWithdrawalCommand command, CancellationToken cancellationToken)
    {
        var loan = await repository.GetByIdAsync(command.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Self-loan {command.LoanId} not found.");

        var transaction = new WaAccount.Investments.Database.Models.SelfLoanTransaction
        {
            SelfLoanId = loan.Id,
            Date = command.Request.Date,
            Amount = Math.Abs(command.Request.Amount),
            Note = command.Request.Note,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await repository.AddTransactionAsync(transaction, cancellationToken);
        logger.LogInformation("Recorded withdrawal/increase of {Amount} PLN for self-loan {LoanId}", command.Request.Amount, command.LoanId);
        return saved.Id;
    }
}
