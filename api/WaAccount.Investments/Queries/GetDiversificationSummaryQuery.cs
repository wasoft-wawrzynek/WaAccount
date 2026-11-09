using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetDiversificationSummaryQuery(string UserId) : IRequest<DiversificationSummary>;

public class GetDiversificationSummaryQueryHandler(
    IInvestmentAccountRepository accountRepository,
    IInvestmentsLedgerService ledgerService,
    IAccountBalancePlnValuationService accountBalancePlnValuationService) : IRequestHandler<GetDiversificationSummaryQuery, DiversificationSummary>
{
    private const string MainCurrencyCode = "PLN";

    private static readonly InvestmentAccountLiquidity[] LiquidityOrder =
    [
        InvestmentAccountLiquidity.Instant,
        InvestmentAccountLiquidity.Delayed,
        InvestmentAccountLiquidity.LockedUntilRetirement,
    ];

    private static readonly MarketInfluence[] MarketInfluenceOrder =
    [
        MarketInfluence.InterestBased,
        MarketInfluence.MarketIndexed,
    ];

    public async Task<DiversificationSummary> Handle(GetDiversificationSummaryQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var state = await ledgerService.BuildStateAsync(request.UserId, cancellationToken);
        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, includeArchived: false, cancellationToken);
        var nonLoanAccounts = accounts
            .Where(account => account.Kind != InvestmentAccountKind.Loan)
            .ToList();

        var plnValuation = await accountBalancePlnValuationService.BuildAsync(nonLoanAccounts, state.AccountBalances, state.MainBalance, cancellationToken);

        var projections = nonLoanAccounts
            .Select(account => ToProjection(account, state.AccountBalances, plnValuation.AccountBalances))
            .ToList();

        var totalValuedPln = projections
            .Where(item => item.ValueForSharePln.HasValue)
            .Sum(item => item.ValueForSharePln ?? 0m);

        var availabilityCategories = LiquidityOrder
            .Select(liquidity => BuildAvailabilityCategory(liquidity, projections, totalValuedPln))
            .ToList();

        var currencyCategories = projections
            .GroupBy(item => item.CurrencyCode, StringComparer.OrdinalIgnoreCase)
            .Select(group => BuildCurrencyCategory(group.Key, group.ToList(), totalValuedPln))
            .OrderByDescending(item => item.Breakdown.ValuePln)
            .ThenBy(item => item.CurrencyCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var marketInfluenceCategories = MarketInfluenceOrder
            .Select(marketInfluence => BuildMarketInfluenceCategory(marketInfluence, projections, totalValuedPln))
            .ToList();

        return new DiversificationSummary
        {
            AccountCount = projections.Count,
            ValuedAccountCount = projections.Count(item => item.ValueForSharePln.HasValue),
            TotalValuedPln = totalValuedPln,
            AvailabilityCategories = availabilityCategories,
            CurrencyCategories = currencyCategories,
            MarketInfluenceCategories = marketInfluenceCategories,
            UnvaluedAccounts = projections
                .Where(item => !item.ValueForSharePln.HasValue)
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .Select(ToDto)
                .ToList(),
        };
    }

    private static DiversificationAvailabilityCategory BuildAvailabilityCategory(
        InvestmentAccountLiquidity liquidity,
        IReadOnlyCollection<AccountProjection> projections,
        decimal totalValuedPln)
    {
        var categoryAccounts = projections
            .Where(item => item.Liquidity == liquidity)
            .OrderByDescending(item => item.ValueForSharePln ?? decimal.MinValue)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var valuePln = categoryAccounts
            .Where(item => item.ValueForSharePln.HasValue)
            .Sum(item => item.ValueForSharePln ?? 0m);

        return new DiversificationAvailabilityCategory
        {
            Liquidity = liquidity.ToContract(),
            Breakdown = BuildBreakdown(valuePln, totalValuedPln, categoryAccounts),
        };
    }

    private static DiversificationCurrencyCategory BuildCurrencyCategory(
        string currencyCode,
        IReadOnlyCollection<AccountProjection> projections,
        decimal totalValuedPln)
    {
        var categoryAccounts = projections
            .OrderByDescending(item => item.ValueForSharePln ?? decimal.MinValue)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var valuePln = categoryAccounts
            .Where(item => item.ValueForSharePln.HasValue)
            .Sum(item => item.ValueForSharePln ?? 0m);

        return new DiversificationCurrencyCategory
        {
            CurrencyCode = currencyCode,
            Breakdown = BuildBreakdown(valuePln, totalValuedPln, categoryAccounts),
        };
    }

    private static DiversificationMarketInfluenceCategory BuildMarketInfluenceCategory(
        MarketInfluence marketInfluence,
        IReadOnlyCollection<AccountProjection> projections,
        decimal totalValuedPln)
    {
        var categoryAccounts = projections
            .Where(item => item.MarketInfluence == marketInfluence)
            .OrderByDescending(item => item.ValueForSharePln ?? decimal.MinValue)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var valuePln = categoryAccounts
            .Where(item => item.ValueForSharePln.HasValue)
            .Sum(item => item.ValueForSharePln ?? 0m);

        return new DiversificationMarketInfluenceCategory
        {
            MarketInfluence = marketInfluence,
            Breakdown = BuildBreakdown(valuePln, totalValuedPln, categoryAccounts),
        };
    }

    private static DiversificationCategoryBreakdown BuildBreakdown(
        decimal valuePln,
        decimal totalValuedPln,
        IReadOnlyCollection<AccountProjection> categoryAccounts)
    {
        return new DiversificationCategoryBreakdown
        {
            ValuePln = valuePln,
            Share = totalValuedPln <= 0m ? 0m : valuePln / totalValuedPln,
            Accounts = categoryAccounts
                .Select(ToDto)
                .ToList(),
        };
    }

    private static DiversificationAccount ToDto(AccountProjection projection)
    {
        return new DiversificationAccount
        {
            Id = projection.Id,
            Name = projection.Name,
            CurrencyCode = projection.CurrencyCode,
            Balance = projection.Balance,
            ApproximateBalancePln = projection.ApproximateBalancePln,
            ValueForSharePln = projection.ValueForSharePln,
        };
    }

    private static AccountProjection ToProjection(
        InvestmentAccount account,
        IReadOnlyDictionary<int, decimal> accountBalances,
        IReadOnlyDictionary<int, decimal?> approximatePlnBalances)
    {
        var balance = accountBalances.TryGetValue(account.Id, out var accountBalance)
            ? accountBalance
            : 0m;

        var approximateBalancePln = approximatePlnBalances.TryGetValue(account.Id, out var value)
            ? value
            : null;

        return new AccountProjection
        {
            Id = account.Id,
            Name = account.Name,
            CurrencyCode = NormalizeCurrencyCode(account.CurrencyCode),
            Liquidity = account.Liquidity,
            Balance = balance,
            ApproximateBalancePln = approximateBalancePln,
            ValueForSharePln = ResolveValueForSharePln(balance, account.CurrencyCode, approximateBalancePln),
            MarketInfluence = account.Kind == InvestmentAccountKind.MarketValued
                ? MarketInfluence.MarketIndexed
                : MarketInfluence.InterestBased,
        };
    }

    private static decimal? ResolveValueForSharePln(decimal balance, string currencyCode, decimal? approximateBalancePln)
    {
        if (string.Equals(currencyCode?.Trim(), MainCurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            return balance;
        }

        return approximateBalancePln;
    }

    private static string NormalizeCurrencyCode(string currencyCode)
    {
        var normalized = currencyCode?.Trim().ToUpperInvariant();
        return string.IsNullOrWhiteSpace(normalized) ? MainCurrencyCode : normalized;
    }

    private sealed class AccountProjection
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;

        public string CurrencyCode { get; init; } = string.Empty;

        public InvestmentAccountLiquidity Liquidity { get; init; }

        public decimal Balance { get; init; }

        public decimal? ApproximateBalancePln { get; init; }

        public decimal? ValueForSharePln { get; init; }

        public MarketInfluence MarketInfluence { get; init; }
    }
}
