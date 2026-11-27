using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Dto;
using FromBodyAttribute = Microsoft.Azure.Functions.Worker.Http.FromBodyAttribute;

namespace WaAccount.Investments.Functions;

public class InvestmentsOperationFunctions(UserContext userContext, ISender sender)
{
    [Function("Investments_CreateExternalFlowOperation")]
    public async Task<IActionResult> CreateExternalFlowOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations/external-flow")] HttpRequest request, [FromBody] ExternalFlowOperationRequest body)
    {
        var operationId = await sender.Send(new CreateExternalFlowCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateExternalFlowOperation")]
    public async Task<IActionResult> UpdateExternalFlowOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/external-flow/{operationId:int}")] HttpRequest request, int operationId, [FromBody] ExternalFlowOperationRequest body)
    {
        await sender.Send(new UpdateExternalFlowCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_CreateTransferOperation")]
    public async Task<IActionResult> CreateTransferOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations/transfer")] HttpRequest request, [FromBody] TransferOperationRequest body)
    {
        var operationId = await sender.Send(new CreateTransferCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateTransferOperation")]
    public async Task<IActionResult> UpdateTransferOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/transfer/{operationId:int}")] HttpRequest request, int operationId, [FromBody] TransferOperationRequest body)
    {
        await sender.Send(new UpdateTransferCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_CreateIncomeCreditOperation")]
    public async Task<IActionResult> CreateIncomeCreditOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations/income-credit")] HttpRequest request, [FromBody] IncomeCreditOperationRequest body)
    {
        var operationId = await sender.Send(new CreateIncomeCreditCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateIncomeCreditOperation")]
    public async Task<IActionResult> UpdateIncomeCreditOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/income-credit/{operationId:int}")] HttpRequest request, int operationId, [FromBody] IncomeCreditOperationRequest body)
    {
        await sender.Send(new UpdateIncomeCreditCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_CreateMarketValuationAdjustmentOperation")]
    public async Task<IActionResult> CreateMarketValuationAdjustmentOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations/market-valuation-adjustment")] HttpRequest request, [FromBody] MarketValuationAdjustmentOperationRequest body)
    {
        var operationId = await sender.Send(new CreateMarketValuationAdjustmentCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateMarketValuationAdjustmentOperation")]
    public async Task<IActionResult> UpdateMarketValuationAdjustmentOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/market-valuation-adjustment/{operationId:int}")] HttpRequest request, int operationId, [FromBody] MarketValuationAdjustmentOperationRequest body)
    {
        await sender.Send(new UpdateMarketValuationAdjustmentCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_CreateLoanInterestAccrualOperation")]
    public async Task<IActionResult> CreateLoanInterestAccrualOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations/loan-interest-accrual")] HttpRequest request, [FromBody] LoanInterestAccrualOperationRequest body)
    {
        var operationId = await sender.Send(new CreateLoanInterestAccrualCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateLoanInterestAccrualOperation")]
    public async Task<IActionResult> UpdateLoanInterestAccrualOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/loan-interest-accrual/{operationId:int}")] HttpRequest request, int operationId, [FromBody] LoanInterestAccrualOperationRequest body)
    {
        await sender.Send(new UpdateLoanInterestAccrualCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_DeleteOperation")]
    public async Task<IActionResult> DeleteOperation([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "investments/operations/{operationId:int}")] HttpRequest request, int operationId)
    {
        await sender.Send(new DeleteOperationCommand(operationId, userContext.UserId ?? string.Empty));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }
}
