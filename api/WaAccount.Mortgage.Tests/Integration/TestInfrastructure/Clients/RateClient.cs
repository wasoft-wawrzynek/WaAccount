using MediatR;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

internal sealed class RateClient(UserContext userContext, ISender sender)
{
    public RateFunctions Functions { get; } = new(userContext, sender);

    public async Task<RateChangesResult> GetRateChangesAsync(int mortgageId)
    {
        var result = await Functions.GetRateChanges(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Rate changes for mortgage {mortgageId} were not found.");
        return (RateChangesResult)result.Value!;
    }

    public async Task SetInterestRatesAsync(int mortgageId, DateTime? firstRateDate, IReadOnlyList<decimal> rates)
    {
        var request = new SetInterestRatesRequest { FirstRateDate = firstRateDate, Rates = rates.ToList() };
        await Functions.SetInterestRates(HttpRequestFactory.CreateJson(request), mortgageId);
    }
}
