using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetLoanDetailsQuery(string UserId, int LoanId) : IRequest<LoanDetails?>;

public class GetLoanDetailsQueryHandler(IInvestmentAccountRepository accountRepository, IInvestmentOperationRepository operationRepository, IInvestmentsLedgerService ledgerService) : IRequestHandler<GetLoanDetailsQuery, LoanDetails?>
{
    public async Task<LoanDetails?> Handle(GetLoanDetailsQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var loan = await accountRepository.GetByIdAsync(request.LoanId, request.UserId, cancellationToken);
        if (loan is null || loan.Kind != InvestmentAccountKind.Loan)
        {
            return null;
        }

        var allOperations = await operationRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(request.UserId, includeArchived: true, cancellationToken);
        var accountKindsById = allAccounts.ToDictionary(item => item.Id, item => item.Kind);
        var accountCurrenciesById = allAccounts.ToDictionary(item => item.Id, item => item.CurrencyCode);
        var state = ledgerService.BuildState(allOperations, accountKindsById, accountCurrenciesById);
        var projectionsForLoan = state.Operations
            .Where(item =>
                item.Operation.SourceAccountId == request.LoanId ||
                item.Operation.DestinationAccountId == request.LoanId)
            .ToList();
        var accountLookup = OperationMapping.CreateAccountLookup(allAccounts);

        return new LoanDetails
        {
            Id = loan.Id,
            Name = loan.Name,
            Purpose = loan.Purpose,
            CreatedAt = loan.CreatedAt,
            UpdatedAt = loan.UpdatedAt,
            Balance = state.AccountBalances.TryGetValue(loan.Id, out var balance) ? balance : 0m,
            Operations = projectionsForLoan.Select(item => OperationMapping.ToItem(item, accountLookup)).ToList()
        };
    }
}
