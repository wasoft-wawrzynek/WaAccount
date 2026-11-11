using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Functions;

public class InvestmentsOperationFunctions(UserContext userContext, ISender sender)
{
    [Function("Investments_CreateExternalFlowOperation")]
    public async Task<IActionResult> CreateExternalFlowOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations/external-flow")] HttpRequest request)
    {
        var body = await request.ReadFromJsonAsync<ExternalFlowOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        var operationId = await sender.Send(new CreateExternalFlowOperationCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateExternalFlowOperation")]
    public async Task<IActionResult> UpdateExternalFlowOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/external-flow/{operationId:int}")] HttpRequest request, int operationId)
    {
        var body = await request.ReadFromJsonAsync<ExternalFlowOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new UpdateExternalFlowOperationCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_CreateTransferOperation")]
    public async Task<IActionResult> CreateTransferOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations/transfer")] HttpRequest request)
    {
        var body = await request.ReadFromJsonAsync<TransferOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        var operationId = await sender.Send(new CreateTransferOperationCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateTransferOperation")]
    public async Task<IActionResult> UpdateTransferOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/transfer/{operationId:int}")] HttpRequest request, int operationId)
    {
        var body = await request.ReadFromJsonAsync<TransferOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new UpdateTransferOperationCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_CreateIncomeCreditOperation")]
    public async Task<IActionResult> CreateIncomeCreditOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations/income-credit")] HttpRequest request)
    {
        var body = await request.ReadFromJsonAsync<IncomeCreditOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        var operationId = await sender.Send(new CreateIncomeCreditOperationCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateIncomeCreditOperation")]
    public async Task<IActionResult> UpdateIncomeCreditOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/income-credit/{operationId:int}")] HttpRequest request, int operationId)
    {
        var body = await request.ReadFromJsonAsync<IncomeCreditOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new UpdateIncomeCreditOperationCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_CreateMarketValuationAdjustmentOperation")]
    public async Task<IActionResult> CreateMarketValuationAdjustmentOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations/market-valuation-adjustment")] HttpRequest request)
    {
        var body = await request.ReadFromJsonAsync<MarketValuationAdjustmentOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        var operationId = await sender.Send(new CreateMarketValuationAdjustmentOperationCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateMarketValuationAdjustmentOperation")]
    public async Task<IActionResult> UpdateMarketValuationAdjustmentOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/market-valuation-adjustment/{operationId:int}")] HttpRequest request, int operationId)
    {
        var body = await request.ReadFromJsonAsync<MarketValuationAdjustmentOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new UpdateMarketValuationAdjustmentOperationCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_CreateLoanInterestAccrualOperation")]
    public async Task<IActionResult> CreateLoanInterestAccrualOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations/loan-interest-accrual")] HttpRequest request)
    {
        var body = await request.ReadFromJsonAsync<LoanInterestAccrualOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        var operationId = await sender.Send(new CreateLoanInterestAccrualOperationCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateLoanInterestAccrualOperation")]
    public async Task<IActionResult> UpdateLoanInterestAccrualOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/loan-interest-accrual/{operationId:int}")] HttpRequest request, int operationId)
    {
        var body = await request.ReadFromJsonAsync<LoanInterestAccrualOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new UpdateLoanInterestAccrualOperationCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_DeleteOperation")]
    public async Task<IActionResult> DeleteOperation([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "investments/operations/{operationId:int}")] HttpRequest request, int operationId)
    {
        await sender.Send(new DeleteOperationCommand(operationId, userContext.UserId ?? string.Empty));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }
}
