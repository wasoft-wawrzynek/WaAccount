using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Commands;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Queries;

namespace WaAccount.Mortgage.Functions;

public class RateFunctions(UserContext userContext, ISender sender)
{
    [Function("Mortgage_GetRateChanges")]
    public async Task<IActionResult> GetRateChanges([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/rate-changes")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetRateChangesQuery(id, userContext.UserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_SetInterestRates")]
    public async Task<IActionResult> SetInterestRates([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/rate-changes")] HttpRequest request, int id)
    {
        var body = await request.ReadFromJsonAsync<SetInterestRatesRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new SetInterestRatesCommand(id, userContext.UserId, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }
}
