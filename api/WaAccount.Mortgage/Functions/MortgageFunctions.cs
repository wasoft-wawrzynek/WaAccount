using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Commands;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Queries;

namespace WaAccount.Mortgage.Functions;

public class MortgageFunctions(ILogger<MortgageFunctions> logger, UserContext userContext, ISender sender)
{
    private string CurrentUserId => userContext.UserId!;

    [Function("Mortgage_GetMortgages")]
    public async Task<IActionResult> GetMortgages([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage")] HttpRequest request)
    {
        try
        {
            var result = await sender.Send(new GetMortgagesQuery(CurrentUserId));
            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving mortgages for user {UserId}", CurrentUserId);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_CreateMortgage")]
    public async Task<IActionResult> CreateMortgage([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage")] HttpRequest request)
    {
        try
        {
            var body = await request.ReadFromJsonAsync<CreateMortgageRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            var mortgageId = await sender.Send(new CreateMortgageCommand(CurrentUserId, userContext.UserEmail, userContext.IdentityProvider, body));
            return new ObjectResult(mortgageId) { StatusCode = StatusCodes.Status201Created };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating mortgage for user {UserId}", CurrentUserId);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_GetDisbursements")]
    public async Task<IActionResult> GetDisbursements([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/disbursements")] HttpRequest request, int id)
    {
        try
        {
            var result = await sender.Send(new GetDisbursementsQuery(id, CurrentUserId));
            if (result is null)
            {
                return new NotFoundResult();
            }

            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving disbursements for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_GetOverpayments")]
    public async Task<IActionResult> GetOverpayments([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/overpayments")] HttpRequest request, int id)
    {
        try
        {
            var result = await sender.Send(new GetOverpaymentsQuery(id, CurrentUserId));
            if (result is null)
            {
                return new NotFoundResult();
            }

            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving overpayments for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_GetRateChanges")]
    public async Task<IActionResult> GetRateChanges([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/rate-changes")] HttpRequest request, int id)
    {
        try
        {
            var result = await sender.Send(new GetRateChangesQuery(id, CurrentUserId));
            if (result is null)
            {
                return new NotFoundResult();
            }

            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving rate changes for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_GetMortgageTimeline")]
    public async Task<IActionResult> GetMortgageTimeline([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/timeline")] HttpRequest request, int id)
    {
        try
        {
            var result = await sender.Send(new GetTimelineQuery(id, CurrentUserId));
            if (result is null)
            {
                return new NotFoundResult();
            }

            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving timeline for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_GetMortgageStats")]
    public async Task<IActionResult> GetMortgageStats([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/stats")] HttpRequest request, int id)
    {
        try
        {
            var result = await sender.Send(new GetMortgageStatsQuery(id, CurrentUserId));
            if (result is null)
            {
                return new NotFoundResult();
            }

            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving mortgage stats for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_SetInterestRates")]
    public async Task<IActionResult> SetInterestRates([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/rate-changes")] HttpRequest request, int id)
    {
        try
        {
            var body = await request.ReadFromJsonAsync<SetInterestRatesRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new SetInterestRatesCommand(id, CurrentUserId, body));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error setting interest rates for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_SetDisbursementDate")]
    public async Task<IActionResult> SetDisbursementDate([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/disbursements/{disbursementId:int}")] HttpRequest request, int id, int disbursementId)
    {
        try
        {
            var body = await request.ReadFromJsonAsync<SetDisbursementDateRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new SetDisbursementDateCommand(id, CurrentUserId, disbursementId, body));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error setting disbursement date for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_AddOverpayment")]
    public async Task<IActionResult> AddOverpayment([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/overpayments")] HttpRequest request, int id)
    {
        try
        {
            var body = await request.ReadFromJsonAsync<AddOverpaymentRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new AddOverpaymentCommand(id, CurrentUserId, body));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding overpayment to mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_UpdateOverpayment")]
    public async Task<IActionResult> UpdateOverpayment([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/overpayments/{overpaymentId:int}")] HttpRequest request, int id, int overpaymentId)
    {
        try
        {
            var body = await request.ReadFromJsonAsync<UpdateOverpaymentRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new UpdateOverpaymentCommand(id, CurrentUserId, overpaymentId, body));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating overpayment {OverpaymentId} for mortgage {MortgageId}", overpaymentId, id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_DeleteOverpayment")]
    public async Task<IActionResult> DeleteOverpayment([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/{id:int}/overpayments/{overpaymentId:int}")] HttpRequest request, int id, int overpaymentId)
    {
        try
        {
            await sender.Send(new DeleteOverpaymentCommand(id, CurrentUserId, overpaymentId));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting overpayment {OverpaymentId} for mortgage {MortgageId}", overpaymentId, id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_GetScenarios")]
    public async Task<IActionResult> GetScenarios([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/scenarios")] HttpRequest request, int id)
    {
        try
        {
            var result = await sender.Send(new GetScenariosQuery(id, CurrentUserId));
            if (result is null)
            {
                return new NotFoundResult();
            }

            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving scenarios for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_CreateScenario")]
    public async Task<IActionResult> CreateScenario([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/scenarios")] HttpRequest request, int id)
    {
        try
        {
            var body = await request.ReadFromJsonAsync<CreateScenarioRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            var scenarioId = await sender.Send(new CreateScenarioCommand(id, CurrentUserId, body));
            return new ObjectResult(scenarioId) { StatusCode = StatusCodes.Status201Created };
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating scenario for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_UpdateScenario")]
    public async Task<IActionResult> UpdateScenario([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}")] HttpRequest request, int id, int scenarioId)
    {
        try
        {
            var body = await request.ReadFromJsonAsync<UpdateScenarioRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new UpdateScenarioCommand(id, scenarioId, CurrentUserId, body));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating scenario {ScenarioId} for mortgage {MortgageId}", scenarioId, id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_DeleteScenario")]
    public async Task<IActionResult> DeleteScenario([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}")] HttpRequest request, int id, int scenarioId)
    {
        try
        {
            await sender.Send(new DeleteScenarioCommand(id, scenarioId, CurrentUserId));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting scenario {ScenarioId} for mortgage {MortgageId}", scenarioId, id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_GetScenarioComparison")]
    public async Task<IActionResult> GetScenarioComparison([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}/comparison")] HttpRequest request, int id, int scenarioId)
    {
        try
        {
            var result = await sender.Send(new GetScenarioComparisonQuery(id, scenarioId, CurrentUserId));
            if (result is null)
            {
                return new NotFoundResult();
            }

            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving comparison for scenario {ScenarioId} of mortgage {MortgageId}", scenarioId, id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_GetOverpaymentStats")]
    public async Task<IActionResult> GetOverpaymentStats([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/overpayment-stats")] HttpRequest request, int id)
    {
        try
        {
            var result = await sender.Send(new GetOverpaymentStatsQuery(id, CurrentUserId));
            if (result is null)
            {
                return new NotFoundResult();
            }

            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving overpayment stats for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_GetProjectedSchedule")]
    public async Task<IActionResult> GetProjectedSchedule([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/projected-schedule")] HttpRequest request, int id)
    {
        try
        {
            var body = await request.ReadFromJsonAsync<ProjectedScheduleRequest>();
            if (body is null || body.MonthlyPayment <= 0)
            {
                return new BadRequestObjectResult("Monthly payment must be greater than 0.");
            }

            var result = await sender.Send(new GetProjectedScheduleQuery(id, CurrentUserId, body.MonthlyPayment));
            if (result is null)
            {
                return new NotFoundResult();
            }

            return new OkObjectResult(result);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating projected schedule for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }
}
