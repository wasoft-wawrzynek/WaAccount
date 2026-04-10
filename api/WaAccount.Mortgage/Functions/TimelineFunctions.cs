using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Queries;

namespace WaAccount.Mortgage.Functions;

public class TimelineFunctions(UserContext userContext, ISender sender)
{
    [Function("Mortgage_GetMortgageTimeline")]
    public async Task<IActionResult> GetMortgageTimeline([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/timeline")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetTimelineQuery(id, userContext.UserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_GetMortgageStats")]
    public async Task<IActionResult> GetMortgageStats([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/stats")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetMortgageStatsQuery(id, userContext.UserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_GetProjectedSchedule")]
    public async Task<IActionResult> GetProjectedSchedule([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/projected-schedule")] HttpRequest request, int id)
    {
        var body = await request.ReadFromJsonAsync<ProjectedScheduleRequest>();
        if (body is null || body.MonthlyPayment <= 0)
        {
            return new BadRequestObjectResult("Monthly payment must be greater than 0.");
        }

        var result = await sender.Send(new GetProjectedScheduleQuery(id, userContext.UserId, body.MonthlyPayment));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }
}
