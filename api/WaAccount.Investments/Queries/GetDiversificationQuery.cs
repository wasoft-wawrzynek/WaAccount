using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetDiversificationQuery(string UserId) : IRequest<DiversificationDto>;

public class GetDiversificationQueryHandler(IRetirementAccountRepository accountRepository, IRetirementTransactionRepository transactionRepository) : IRequestHandler<GetDiversificationQuery, DiversificationDto>
{
    public async Task<DiversificationDto> Handle(GetDiversificationQuery request, CancellationToken cancellationToken)
    {
        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var transactions = await transactionRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        var activeAccounts = accounts.Where(a => a.IsActive).ToList();

        var valuesById = activeAccounts.ToDictionary(
            a => a.Id,
            a => GetAccountsQueryHandler.CalculateCurrentValue(a, transactions).ValuePln
        );

        var total = valuesById.Values.Sum();

        var plnValue = activeAccounts
            .Where(a => string.Equals(a.Currency, "PLN", StringComparison.OrdinalIgnoreCase))
            .Sum(a => valuesById[a.Id]);

        var foreignValue = total - plnValue;

        var byCurrency = activeAccounts
            .GroupBy(a => a.Currency.ToUpperInvariant())
            .Select(g =>
            {
                var value = g.Sum(a => valuesById[a.Id]);
                return new CurrencyBreakdownDto(g.Key, value, total == 0 ? 0 : Math.Round(value / total * 100, 2));
            })
            .OrderByDescending(c => c.ValuePln)
            .ToList();

        var byLiquidity = activeAccounts
            .GroupBy(a => a.LiquidityType.ToString())
            .Select(g =>
            {
                var value = g.Sum(a => valuesById[a.Id]);
                return new LiquidityBreakdownDto(g.Key, value, total == 0 ? 0 : Math.Round(value / total * 100, 2));
            })
            .OrderByDescending(l => l.ValuePln)
            .ToList();

        var byType = activeAccounts
            .GroupBy(a => a.AccountType.ToString())
            .Select(g =>
            {
                var value = g.Sum(a => valuesById[a.Id]);
                return new TypeBreakdownDto(g.Key, value, total == 0 ? 0 : Math.Round(value / total * 100, 2));
            })
            .OrderByDescending(t => t.ValuePln)
            .ToList();

        return new DiversificationDto(total, plnValue, foreignValue, byCurrency, byLiquidity, byType);
    }
}
