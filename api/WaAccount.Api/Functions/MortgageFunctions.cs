using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Api.Auth;
using WaAccount.Mortgage.Commands;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Queries;

namespace WaAccount.Api.Functions;

public class MortgageFunctions(ILogger<MortgageFunctions> logger, UserContext userContext, ISender sender)
{
    [Function("GetMortgages")]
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

    [Function("CreateMortgage")]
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

            var mortgageId = await sender.Send(new CreateMortgageCommand(userContext.UserId, body));
            return new ObjectResult(new { id = mortgageId }) { StatusCode = StatusCodes.Status201Created };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating mortgage for user {UserId}", userContext.UserId);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("GetMortgageSchedule")]
    public async Task<IActionResult> GetMortgageSchedule(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/schedule")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GetMortgageSchedule));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var result = await sender.Send(new GetMortgageScheduleQuery(id, userContext.UserId));
            if (result is null)
            {
                return new NotFoundResult();
            }

            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving schedule for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("GetMortgageTimeline")]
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

            var result = await sender.Send(new GetMortgageTimelineQuery(id, userContext.UserId));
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

    [Function("SetInterestRates")]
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

    [Function("SetDisbursementDate")]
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

    [Function("AddOverpayment")]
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

    [Function("UpdateOverpayment")]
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

    [Function("DeleteOverpayment")]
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
}
