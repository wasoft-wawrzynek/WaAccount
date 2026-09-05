using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetProfitabilityQuery(string UserId) : IRequest<ProfitabilityDto>;

public class GetProfitabilityQueryHandler(IRetirementAccountRepository accountRepository, IRetirementTransactionRepository transactionRepository) : IRequestHandler<GetProfitabilityQuery, ProfitabilityDto>
{
    public async Task<ProfitabilityDto> Handle(GetProfitabilityQuery request, CancellationToken cancellationToken)
    {
        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var transactions = await transactionRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        var result = accounts.Select(a => ComputeAccountProfitability(a, transactions)).ToList();

        return new ProfitabilityDto(result);
    }

    private static AccountProfitabilityDto ComputeAccountProfitability(RetirementAccount account, IEnumerable<RetirementTransaction> allTransactions)
    {
        var accountTxs = allTransactions
            .Where(t => t.AccountId == account.Id || t.TargetAccountId == account.Id)
            .OrderBy(t => t.Date)
            .ToList();

        if (!accountTxs.Any())
        {
            return new AccountProfitabilityDto(account.Id, account.Name, account.Currency, new List<YearProfitabilityDto>());
        }

        var firstYear = accountTxs.Min(t => t.Date.Year);
        var years = Enumerable.Range(firstYear, DateTime.UtcNow.Year - firstYear + 1);
        var yearlyResults = new List<YearProfitabilityDto>();

        decimal runningValuePln = 0;

        foreach (var year in years)
        {
            var startValue = runningValuePln;
            decimal netInvested = 0;

            var yearTxs = accountTxs.Where(t => t.Date.Year == year).ToList();

            foreach (var t in yearTxs)
            {
                switch (t.TransactionType)
                {
                    case TransactionType.PortfolioValuationSnapshot:
                        if (t.AccountId == account.Id)
                            runningValuePln = t.AmountPln;
                        break;

                    case TransactionType.ExternalDeposit:
                        runningValuePln += t.AmountPln;
                        netInvested += t.AmountPln;
                        break;

                    case TransactionType.ExternalWithdrawal:
                        runningValuePln -= t.AmountPln;
                        netInvested -= t.AmountPln;
                        break;

                    case TransactionType.InterestCredit:
                        runningValuePln += t.AmountPln;
                        break;

                    case TransactionType.InternalTransfer:
                        if (t.AccountId == account.Id)
                            runningValuePln -= t.AmountPln;
                        else if (t.TargetAccountId == account.Id)
                            runningValuePln += t.AmountPln;
                        break;
                }
            }

            var endValue = runningValuePln;
            var gainLoss = endValue - startValue - netInvested;
            var baseForReturn = startValue + netInvested;
            decimal? returnPct = baseForReturn == 0 ? null : Math.Round(gainLoss / baseForReturn * 100, 2);

            yearlyResults.Add(new YearProfitabilityDto(year, startValue, endValue, netInvested, gainLoss, returnPct));
        }

        return new AccountProfitabilityDto(account.Id, account.Name, account.Currency, yearlyResults);
    }
}
