using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetLoanDetailsQuery(string UserId, int LoanId) : IRequest<LoanDetails?>;

public class GetLoanDetailsQueryHandler(ILoanRepository loanRepository, IAccountRepository accountRepository, IOperationRepository operationRepository, IInvestmentsLedgerService ledgerService) : IRequestHandler<GetLoanDetailsQuery, LoanDetails?>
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
        var allAccounts = await accountRepository.GetByUserIdAsync(request.UserId, includeInactive: true, cancellationToken);
        var accountKindsById = allAccounts.ToDictionary(item => item.Id, item => item.AccountType);
        var accountCurrenciesById = allAccounts.ToDictionary(item => item.Id, item => item.CurrencyCode);
        var state = ledgerService.BuildState(allOperations, accountKindsById, accountCurrenciesById);
        var projectionsForLoan = state.Operations
            .Where(item =>
                item.SourceAccountId == loan.AccountId ||
                item.DestinationAccountId == loan.AccountId)
            .ToList();
        var accountLookup = OperationMapping.CreateAccountLookup(allAccounts);

        return new LoanDetails
        {
            Id = loan.Id,
            AccountId = loan.AccountId,
            Name = loan.Name,
            Purpose = loan.Description ?? string.Empty,
            CreatedAt = loan.StartDate,
            UpdatedAt = loan.StartDate,
            Balance = state.AccountBalances.TryGetValue(loan.AccountId, out var balance) ? balance : 0m,
            Operations = projectionsForLoan.Select(item => OperationMapping.ToItem(item, accountLookup)).ToList()
        };
    }
}
