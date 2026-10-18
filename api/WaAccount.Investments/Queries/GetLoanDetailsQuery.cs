using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetLoanDetailsQuery(string UserId, int LoanId) : IRequest<LoanDetails?>;

public class GetLoanDetailsQueryHandler(ILoanRepository loanRepository, IInvestmentOperationRepository operationRepository, IInvestmentsLedgerService ledgerService) : IRequestHandler<GetLoanDetailsQuery, LoanDetails?>
{
    public async Task<LoanDetails?> Handle(GetLoanDetailsQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var loan = await loanRepository.GetByIdAsync(request.LoanId, request.UserId, cancellationToken);
        if (loan is null)
        {
            return null;
        }

        var allOperations = await operationRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var state = ledgerService.BuildState(allOperations);
        var projectionsForLoan = state.Operations.Where(item => item.Operation.LoanId == request.LoanId).ToList();
        var loanNames = OperationMapping.CreateLoanNameLookup([loan]);

        return new LoanDetails
        {
            Id = loan.Id,
            Name = loan.Name,
            Purpose = loan.Purpose,
            CreatedAt = loan.CreatedAt,
            UpdatedAt = loan.UpdatedAt,
            Balance = state.LoanBalances.TryGetValue(loan.Id, out var balance) ? balance : 0m,
            Operations = projectionsForLoan.Select(item => OperationMapping.ToItem(item, loanNames)).ToList()
        };
    }
}
