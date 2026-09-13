using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetSelfLoansQuery(string UserId) : IRequest<IReadOnlyList<SelfLoan>>;

public class GetSelfLoansQueryHandler(ISelfLoanRepository repository) : IRequestHandler<GetSelfLoansQuery, IReadOnlyList<SelfLoan>>
{
    public async Task<IReadOnlyList<SelfLoan>> Handle(GetSelfLoansQuery request, CancellationToken cancellationToken)
    {
        var loans = await repository.GetByUserIdAsync(request.UserId, cancellationToken);
        return loans.Select(l => new SelfLoan(
            l.Id,
            l.Name,
            l.InterestRatePercent,
            l.Transactions.Sum(t => t.Amount),
            l.IsActive
        )).ToList();
    }
}

public record GetSelfLoanTransactionsQuery(string UserId, int LoanId) : IRequest<(SelfLoan Loan, IReadOnlyList<SelfLoanTransaction> Transactions)>;

public class GetSelfLoanTransactionsQueryHandler(ISelfLoanRepository repository) : IRequestHandler<GetSelfLoanTransactionsQuery, (SelfLoan Loan, IReadOnlyList<SelfLoanTransaction> Transactions)>
{
    public async Task<(SelfLoan Loan, IReadOnlyList<SelfLoanTransaction> Transactions)> Handle(GetSelfLoanTransactionsQuery request, CancellationToken cancellationToken)
    {
        var loan = await repository.GetByIdAsync(request.LoanId, request.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Self-loan {request.LoanId} not found.");
        var loanDto = new SelfLoan(
            loan.Id,
            loan.Name,
            loan.InterestRatePercent,
            loan.Transactions.Sum(t => t.Amount),
            loan.IsActive
        );

        var txDtos = loan.Transactions
            .Select(t => new SelfLoanTransaction(t.Id, t.Date, t.Amount, t.Note))
            .ToList();

        return (loanDto, txDtos);
    }
}
