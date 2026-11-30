using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Extensions;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetDiversificationSummaryQuery(string UserId) : IRequest<DiversificationSummary>;

public class GetDiversificationSummaryQueryHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IAccountBalancePlnValuationService accountBalancePlnValuationService) : IRequestHandler<GetDiversificationSummaryQuery, DiversificationSummary>
{
    private static readonly Liquidity[] LiquidityOrder =
    [
        Liquidity.Instant,
        Liquidity.Delayed,
        Liquidity.LockedUntilRetirement,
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

        var allOperations = await operationRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(request.UserId, includeInactive: true, cancellationToken);
        var state = LedgerState.Build(allOperations, allAccounts);
        var nonLoanAccounts = allAccounts
            .Where(account => account.IsActive && !account.IsLoan())
            .ToList();

        var approximatePlnBalances = await accountBalancePlnValuationService.GetApproximatePlnBalancesAsync(nonLoanAccounts, state.AccountBalances, cancellationToken);

        var projections = nonLoanAccounts
            .Select(account => ToProjection(account, state.AccountBalances, approximatePlnBalances))
            .ToList();

        var totalValuedPln = projections
            .Where(item => item.ValueForSharePln.HasValue)
            .Sum(item => item.ValueForSharePln ?? 0m);

        var availabilityCategories = LiquidityOrder
            .Select(liquidity => BuildAvailabilityCategory(liquidity, projections, totalValuedPln))
            .ToList();

        var currencyCategories = projections
            .GroupBy(item => item.CurrencyCode)
            .Select(group => BuildCurrencyCategory(group.Key, group.ToList(), totalValuedPln))
            .OrderByDescending(item => item.Breakdown.ValuePln)
            .ThenBy(item => item.CurrencyCode, StringComparer.Ordinal)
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
        Liquidity liquidity,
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
        IReadOnlyCollection<AccountProjection> categoryAccounts) => new DiversificationCategoryBreakdown
        {
            ValuePln = valuePln,
            Share = totalValuedPln <= 0m ? 0m : valuePln / totalValuedPln,
            Accounts = categoryAccounts
                .Select(ToDto)
                .ToList(),
        };

    private static DiversificationAccount ToDto(AccountProjection projection) => new DiversificationAccount
    {
        Id = projection.Id,
        Name = projection.Name,
        CurrencyCode = projection.CurrencyCode,
        Balance = projection.Balance,
        ApproximateBalancePln = projection.ApproximateBalancePln,
        ValueForSharePln = projection.ValueForSharePln,
    };

    private static AccountProjection ToProjection(
        Account account,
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
            CurrencyCode = account.CurrencyCode,
            Liquidity = account.Liquidity,
            Balance = balance,
            ApproximateBalancePln = approximateBalancePln,
            ValueForSharePln = account.IsInMainCurrency() ? balance : approximateBalancePln,
            MarketInfluence = account.IsMarketValued()
                ? MarketInfluence.MarketIndexed
                : MarketInfluence.InterestBased,
        };
    }

    private sealed class AccountProjection
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;

        public string CurrencyCode { get; init; } = string.Empty;

        public Liquidity Liquidity { get; init; }

        public decimal Balance { get; init; }

        public decimal? ApproximateBalancePln { get; init; }

        public decimal? ValueForSharePln { get; init; }

        public MarketInfluence MarketInfluence { get; init; }
    }
}
