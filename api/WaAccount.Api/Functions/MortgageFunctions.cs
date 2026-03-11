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

    [Function("RecordTrancheDisbursement")]
    public async Task<IActionResult> RecordTrancheDisbursement(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/tranches/disbursements")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(RecordTrancheDisbursement));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var body = await request.ReadFromJsonAsync<RecordTrancheDisbursementRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new RecordTrancheDisbursementCommand(id, userContext.UserId, body));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error recording tranche disbursement for mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("AddInterestRateChange")]
    public async Task<IActionResult> AddInterestRateChange(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/rate-changes")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(AddInterestRateChange));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var body = await request.ReadFromJsonAsync<AddInterestRateChangeRequest>();
            if (body is null)
            {
                return new BadRequestObjectResult("Invalid request body.");
            }

            await sender.Send(new AddInterestRateChangeCommand(id, userContext.UserId, body));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding interest rate change to mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("RemoveLastInterestRateChange")]
    public async Task<IActionResult> RemoveLastInterestRateChange(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/{id:int}/rate-changes/last")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(RemoveLastInterestRateChange));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            await sender.Send(new RemoveLastInterestRateChangeCommand(id, userContext.UserId));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error removing last interest rate change from mortgage {MortgageId}", id);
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

    [Function("RemoveLastOverpayment")]
    public async Task<IActionResult> RemoveLastOverpayment(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/{id:int}/overpayments/last")] HttpRequest request,
        int id)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(RemoveLastOverpayment));

        try
        {
            if (string.IsNullOrWhiteSpace(userContext.UserId))
            {
                return new UnauthorizedResult();
            }

            await sender.Send(new RemoveLastOverpaymentCommand(id, userContext.UserId));
            return new StatusCodeResult(StatusCodes.Status204NoContent);
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error removing last overpayment from mortgage {MortgageId}", id);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }
}
