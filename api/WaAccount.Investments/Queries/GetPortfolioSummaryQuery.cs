using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetPortfolioSummaryQuery(string UserId) : IRequest<PortfolioSummary>;

public class GetPortfolioSummaryQueryHandler(IRetirementAccountRepository accountRepository, IRetirementTransactionRepository transactionRepository) : IRequestHandler<GetPortfolioSummaryQuery, PortfolioSummary>
{
    public async Task<PortfolioSummary> Handle(GetPortfolioSummaryQuery request, CancellationToken cancellationToken)
    {
        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var transactions = await transactionRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        var activeAccounts = accounts.Where(a => a.IsActive).ToList();

        var accountSummaries = activeAccounts.Select(a =>
        {
            var (valuePln, valueForeign) = GetAccountsQueryHandler.CalculateCurrentValue(a, transactions);
            return new AccountSummary(
                a.Id,
                a.Name,
                a.Currency,
                a.AccountType.ToString(),
                a.LiquidityType.ToString(),
                valuePln,
                valueForeign
            );
        }).ToList();

        var total = accountSummaries.Sum(a => a.CurrentValuePln);

        return new PortfolioSummary(total, accountSummaries);
    }
}
