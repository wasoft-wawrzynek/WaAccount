using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

internal sealed class ScenarioClient(UserContext userContext, ISender sender)
{
    public ScenarioFunctions Functions { get; } = new(userContext, sender);

    public async Task<int> CreateScenarioAsync(int mortgageId, CreateScenarioRequest request)
    {
        var result = await Functions.CreateScenario(HttpRequestFactory.CreateJson(request), mortgageId) as ObjectResult
            ?? throw new InvalidOperationException("CreateScenario did not return an object payload.");

        if (result.StatusCode != StatusCodes.Status201Created)
        {
            throw new InvalidOperationException($"CreateScenario returned unexpected status code '{result.StatusCode?.ToString() ?? "null"}'.");
        }

        return (int)result.Value!;
    }

    public async Task<ScenarioComparison> GetScenarioComparisonAsync(int mortgageId, int scenarioId)
    {
        var result = await Functions.GetScenarioComparison(HttpRequestFactory.Create(), mortgageId, scenarioId) as OkObjectResult
            ?? throw new InvalidOperationException($"Scenario comparison for mortgage {mortgageId} scenario {scenarioId} was not found.");
        return (ScenarioComparison)result.Value!;
    }
}
