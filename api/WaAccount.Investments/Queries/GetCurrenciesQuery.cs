using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

/// <summary>Currencies an investment account can be created in.</summary>
public record GetCurrenciesQuery : IRequest<List<CurrencyItem>>;

public class GetCurrenciesQueryHandler(ICurrencyRepository currencyRepository) : IRequestHandler<GetCurrenciesQuery, List<CurrencyItem>>
{
    public async Task<List<CurrencyItem>> Handle(GetCurrenciesQuery request, CancellationToken cancellationToken)
    {
        var currencies = await currencyRepository.GetAllAsync(cancellationToken);
        return currencies
            .Select(item => new CurrencyItem { Code = item.Code, Name = item.Name })
            .ToList();
    }
}
