using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

internal sealed class MortgageClient(MortgageFunctions functions)
{
    public async Task<int> CreateMortgageAsync(CreateMortgageRequest request)
    {
        var result = await functions.CreateMortgage(HttpRequestFactory.CreateJson(request)) as ObjectResult
            ?? throw new InvalidOperationException("CreateMortgage did not return an object payload.");

        if (result.StatusCode != StatusCodes.Status201Created)
        {
            throw new InvalidOperationException($"CreateMortgage returned unexpected status code '{result.StatusCode?.ToString() ?? "null"}'.");
        }

        return (int)result.Value!;
    }

    public async Task<List<MortgageListItem>> GetMortgagesAsync()
    {
        var result = (OkObjectResult)await functions.GetMortgages(HttpRequestFactory.Create());
        return (List<MortgageListItem>)result.Value!;
    }
}
