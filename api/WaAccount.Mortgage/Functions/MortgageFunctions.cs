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
    [Function("Mortgage_GetMortgages")]
    public async Task<IActionResult> GetMortgages(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetMortgages));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var result = await sender.Send(new GetMortgagesQuery(userContext.UserId));
            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving mortgages for user {UserId}", userContext.UserId);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_CreateMortgage")]
    public async Task<IActionResult> CreateMortgage(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(CreateMortgage));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var body = await request.ReadFromJsonAsync<CreateMortgageRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            var mortgageId = await sender.Send(new CreateMortgageCommand(userContext.UserId, userContext.UserEmail, userContext.IdentityProvider, body));
            return new ObjectResult(mortgageId) { StatusCode = StatusCodes.Status201Created };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating mortgage for user {UserId}", userContext.UserId);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("Mortgage_GetDisbursements")]
    public async Task<IActionResult> GetDisbursements(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/disbursements")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetDisbursements));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var result = await sender.Send(new GetDisbursementsQuery(id, userContext.UserId));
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
    public async Task<IActionResult> GetOverpayments(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/overpayments")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetOverpayments));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var result = await sender.Send(new GetOverpaymentsQuery(id, userContext.UserId));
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
    public async Task<IActionResult> GetRateChanges(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/rate-changes")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetRateChanges));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var result = await sender.Send(new GetRateChangesQuery(id, userContext.UserId));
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
    public async Task<IActionResult> GetMortgageTimeline(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/timeline")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetMortgageTimeline));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var result = await sender.Send(new GetTimelineQuery(id, userContext.UserId));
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
    public async Task<IActionResult> GetMortgageStats(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/stats")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetMortgageStats));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var result = await sender.Send(new GetMortgageStatsQuery(id, userContext.UserId));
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
    public async Task<IActionResult> SetInterestRates(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/rate-changes")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(SetInterestRates));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var body = await request.ReadFromJsonAsync<SetInterestRatesRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new SetInterestRatesCommand(id, userContext.UserId, body));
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
    public async Task<IActionResult> SetDisbursementDate(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/disbursements/{disbursementId:int}")] HttpRequest request,
        int id,
        int disbursementId)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(SetDisbursementDate));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var body = await request.ReadFromJsonAsync<SetDisbursementDateRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new SetDisbursementDateCommand(id, userContext.UserId, disbursementId, body));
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
    public async Task<IActionResult> AddOverpayment(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/overpayments")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(AddOverpayment));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var body = await request.ReadFromJsonAsync<AddOverpaymentRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new AddOverpaymentCommand(id, userContext.UserId, body));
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
    public async Task<IActionResult> UpdateOverpayment(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/overpayments/{overpaymentId:int}")] HttpRequest request,
        int id,
        int overpaymentId)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(UpdateOverpayment));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var body = await request.ReadFromJsonAsync<UpdateOverpaymentRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new UpdateOverpaymentCommand(id, userContext.UserId, overpaymentId, body));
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
    public async Task<IActionResult> DeleteOverpayment(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/{id:int}/overpayments/{overpaymentId:int}")] HttpRequest request,
        int id,
        int overpaymentId)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(DeleteOverpayment));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            await sender.Send(new DeleteOverpaymentCommand(id, userContext.UserId, overpaymentId));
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
    public async Task<IActionResult> GetScenarios(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/scenarios")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetScenarios));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var result = await sender.Send(new GetScenariosQuery(id, userContext.UserId));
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
    public async Task<IActionResult> CreateScenario(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/scenarios")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(CreateScenario));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var body = await request.ReadFromJsonAsync<CreateScenarioRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            var scenarioId = await sender.Send(new CreateScenarioCommand(id, userContext.UserId, body));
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
    public async Task<IActionResult> UpdateScenario(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}")] HttpRequest request,
        int id,
        int scenarioId)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(UpdateScenario));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var body = await request.ReadFromJsonAsync<UpdateScenarioRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new UpdateScenarioCommand(id, scenarioId, userContext.UserId, body));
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
    public async Task<IActionResult> DeleteScenario(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}")] HttpRequest request,
        int id,
        int scenarioId)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(DeleteScenario));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            await sender.Send(new DeleteScenarioCommand(id, scenarioId, userContext.UserId));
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
    public async Task<IActionResult> GetScenarioComparison(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/scenarios/{scenarioId:int}/comparison")] HttpRequest request,
        int id,
        int scenarioId)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetScenarioComparison));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var result = await sender.Send(new GetScenarioComparisonQuery(id, scenarioId, userContext.UserId));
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
    public async Task<IActionResult> GetOverpaymentStats(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/overpayment-stats")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetOverpaymentStats));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var result = await sender.Send(new GetOverpaymentStatsQuery(id, userContext.UserId));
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
    public async Task<IActionResult> GetProjectedSchedule(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/projected-schedule")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetProjectedSchedule));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var body = await request.ReadFromJsonAsync<ProjectedScheduleRequest>();
            if (body is null || body.MonthlyPayment <= 0)
            {
                return new BadRequestObjectResult("Monthly payment must be greater than 0.");
            }

            var result = await sender.Send(new GetProjectedScheduleQuery(id, userContext.UserId, body.MonthlyPayment));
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
