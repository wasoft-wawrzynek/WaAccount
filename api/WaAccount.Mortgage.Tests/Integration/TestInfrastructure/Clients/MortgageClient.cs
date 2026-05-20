using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

internal sealed class MortgageClient(UserContext userContext, ISender sender)
{
    public MortgageFunctions Functions { get; } = new(userContext, sender);

    public async Task<int> CreateMortgageAsync(CreateMortgageRequest request)
    {
        var result = await Functions.CreateMortgage(HttpRequestFactory.CreateJson(request)) as ObjectResult
            ?? throw new InvalidOperationException("CreateMortgage did not return an object payload.");

        if (result.StatusCode != StatusCodes.Status201Created)
        {
            throw new InvalidOperationException($"CreateMortgage returned unexpected status code '{result.StatusCode?.ToString() ?? "null"}'.");
        }

        return (int)result.Value!;
    }

    public async Task<List<MortgageListItem>> GetMortgagesAsync()
    {
        var result = (OkObjectResult)await Functions.GetMortgages(HttpRequestFactory.Create());
        return (List<MortgageListItem>)result.Value!;
    }

    public async Task ShareMortgageAsync(int mortgageId, ShareMortgageRequest request)
    {
        var result = await Functions.ShareMortgage(HttpRequestFactory.CreateJson(request), mortgageId) as StatusCodeResult
            ?? throw new InvalidOperationException("ShareMortgage did not return a status code response.");

        if (result.StatusCode != StatusCodes.Status204NoContent)
        {
            throw new InvalidOperationException($"ShareMortgage returned unexpected status code '{result.StatusCode}'.");
        }
    }
}
