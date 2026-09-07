using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record UpdateSelfLoanCommand(string UserId, int LoanId, UpdateSelfLoanRequest Request) : IRequest;

public class UpdateSelfLoanCommandHandler(ISelfLoanRepository loanRepository) : IRequestHandler<UpdateSelfLoanCommand>
{
    public async Task Handle(UpdateSelfLoanCommand command, CancellationToken cancellationToken)
    {
        var loan = await loanRepository.GetByIdAsync(command.LoanId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Self-loan {command.LoanId} not found.");

        loan.Name = command.Request.Name;
        loan.InterestRatePercent = command.Request.InterestRatePercent;
        loan.IsActive = command.Request.IsActive;

        await loanRepository.UpdateAsync(loan, cancellationToken);
    }
}
