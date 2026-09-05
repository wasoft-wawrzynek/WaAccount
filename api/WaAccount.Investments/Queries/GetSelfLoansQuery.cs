using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetSelfLoansQuery(string UserId) : IRequest<IReadOnlyList<SelfLoanDto>>;

public class GetSelfLoansQueryHandler(ISelfLoanRepository repository) : IRequestHandler<GetSelfLoansQuery, IReadOnlyList<SelfLoanDto>>
{
    public async Task<IReadOnlyList<SelfLoanDto>> Handle(GetSelfLoansQuery request, CancellationToken cancellationToken)
    {
        var loans = await repository.GetByUserIdAsync(request.UserId, cancellationToken);
        return loans.Select(l => new SelfLoanDto(
            l.Id,
            l.Name,
            l.InterestRatePercent,
            l.Transactions.Sum(t => t.Amount),
            l.IsActive
        )).ToList();
    }
}

public record GetSelfLoanTransactionsQuery(string UserId, int LoanId) : IRequest<(SelfLoanDto Loan, IReadOnlyList<SelfLoanTransactionDto> Transactions)>;

public class GetSelfLoanTransactionsQueryHandler(ISelfLoanRepository repository) : IRequestHandler<GetSelfLoanTransactionsQuery, (SelfLoanDto Loan, IReadOnlyList<SelfLoanTransactionDto> Transactions)>
{
    public async Task<(SelfLoanDto Loan, IReadOnlyList<SelfLoanTransactionDto> Transactions)> Handle(GetSelfLoanTransactionsQuery request, CancellationToken cancellationToken)
    {
        var loan = await repository.GetByIdAsync(request.LoanId, request.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Self-loan {request.LoanId} not found.");

        var loanDto = new SelfLoanDto(
            loan.Id,
            loan.Name,
            loan.InterestRatePercent,
            loan.Transactions.Sum(t => t.Amount),
            loan.IsActive
        );

        var txDtos = loan.Transactions
            .Select(t => new SelfLoanTransactionDto(t.Id, t.Date, t.Amount, t.Note))
            .ToList();

        return (loanDto, txDtos);
    }
}
