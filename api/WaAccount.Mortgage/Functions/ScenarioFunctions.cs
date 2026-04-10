using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Commands;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Queries;

namespace WaAccount.Mortgage.Functions;

public class ScenarioFunctions(UserContext userContext, ISender sender)
{
    [Function("Mortgage_GetScenarios")]
    public async Task<IActionResult> GetScenarios([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/scenarios")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetScenariosQuery(id, userContext.UserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_CreateScenario")]
    public async Task<IActionResult> CreateScenario([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/scenarios")] HttpRequest request, int id)
    {
        var body = await request.ReadFromJsonAsync<CreateScenarioRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        var scenarioId = await sender.Send(new CreateScenarioCommand(id, userContext.UserId, body));
        return new ObjectResult(scenarioId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Mortgage_UpdateScenario")]
    public async Task<IActionResult> UpdateScenario([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}")] HttpRequest request, int id, int scenarioId)
    {
        var body = await request.ReadFromJsonAsync<UpdateScenarioRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new UpdateScenarioCommand(id, scenarioId, userContext.UserId, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_DeleteScenario")]
    public async Task<IActionResult> DeleteScenario([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}")] HttpRequest request, int id, int scenarioId)
    {
        await sender.Send(new DeleteScenarioCommand(id, scenarioId, userContext.UserId));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_GetScenarioComparison")]
    public async Task<IActionResult> GetScenarioComparison([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}/comparison")] HttpRequest request, int id, int scenarioId)
    {
        var result = await sender.Send(new GetScenarioComparisonQuery(id, scenarioId, userContext.UserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }
}
