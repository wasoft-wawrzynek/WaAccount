using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Commands;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Queries;

namespace WaAccount.Mortgage.Functions;

public class MortgageFunctions(UserContext userContext, ISender sender)
{
    private string CurrentUserId => userContext.UserId!;

    [Function("Mortgage_GetMortgages")]
    public async Task<IActionResult> GetMortgages([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage")] HttpRequest request)
    {
        var result = await sender.Send(new GetMortgagesQuery(CurrentUserId));
        return new OkObjectResult(result);
    }

    [Function("Mortgage_CreateMortgage")]
    public async Task<IActionResult> CreateMortgage([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage")] HttpRequest request)
    {
        var body = await request.ReadFromJsonAsync<CreateMortgageRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        var mortgageId = await sender.Send(new CreateMortgageCommand(CurrentUserId, userContext.UserEmail, userContext.IdentityProvider, body));
        return new ObjectResult(mortgageId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Mortgage_GetDisbursements")]
    public async Task<IActionResult> GetDisbursements([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/disbursements")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetDisbursementsQuery(id, CurrentUserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_GetOverpayments")]
    public async Task<IActionResult> GetOverpayments([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/overpayments")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetOverpaymentsQuery(id, CurrentUserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_GetRateChanges")]
    public async Task<IActionResult> GetRateChanges([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/rate-changes")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetRateChangesQuery(id, CurrentUserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_GetMortgageTimeline")]
    public async Task<IActionResult> GetMortgageTimeline([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/timeline")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetTimelineQuery(id, CurrentUserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_GetMortgageStats")]
    public async Task<IActionResult> GetMortgageStats([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/stats")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetMortgageStatsQuery(id, CurrentUserId));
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

        await sender.Send(new SetInterestRatesCommand(id, CurrentUserId, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_SetDisbursementDate")]
    public async Task<IActionResult> SetDisbursementDate([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/disbursements/{disbursementId:int}")] HttpRequest request, int id, int disbursementId)
    {
        var body = await request.ReadFromJsonAsync<SetDisbursementDateRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new SetDisbursementDateCommand(id, CurrentUserId, disbursementId, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_AddOverpayment")]
    public async Task<IActionResult> AddOverpayment([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/overpayments")] HttpRequest request, int id)
    {
        var body = await request.ReadFromJsonAsync<AddOverpaymentRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new AddOverpaymentCommand(id, CurrentUserId, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_UpdateOverpayment")]
    public async Task<IActionResult> UpdateOverpayment([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/overpayments/{overpaymentId:int}")] HttpRequest request, int id, int overpaymentId)
    {
        var body = await request.ReadFromJsonAsync<UpdateOverpaymentRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new UpdateOverpaymentCommand(id, CurrentUserId, overpaymentId, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_DeleteOverpayment")]
    public async Task<IActionResult> DeleteOverpayment([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/{id:int}/overpayments/{overpaymentId:int}")] HttpRequest request, int id, int overpaymentId)
    {
        await sender.Send(new DeleteOverpaymentCommand(id, CurrentUserId, overpaymentId));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_GetScenarios")]
    public async Task<IActionResult> GetScenarios([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/scenarios")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetScenariosQuery(id, CurrentUserId));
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

        var scenarioId = await sender.Send(new CreateScenarioCommand(id, CurrentUserId, body));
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

        await sender.Send(new UpdateScenarioCommand(id, scenarioId, CurrentUserId, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_DeleteScenario")]
    public async Task<IActionResult> DeleteScenario([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}")] HttpRequest request, int id, int scenarioId)
    {
        await sender.Send(new DeleteScenarioCommand(id, scenarioId, CurrentUserId));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_GetScenarioComparison")]
    public async Task<IActionResult> GetScenarioComparison([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}/comparison")] HttpRequest request, int id, int scenarioId)
    {
        var result = await sender.Send(new GetScenarioComparisonQuery(id, scenarioId, CurrentUserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_GetOverpaymentStats")]
    public async Task<IActionResult> GetOverpaymentStats([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/overpayment-stats")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetOverpaymentStatsQuery(id, CurrentUserId));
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

        var result = await sender.Send(new GetProjectedScheduleQuery(id, CurrentUserId, body.MonthlyPayment));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }
}
