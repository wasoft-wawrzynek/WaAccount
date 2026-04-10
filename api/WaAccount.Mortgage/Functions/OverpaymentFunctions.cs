using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Commands;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Queries;

namespace WaAccount.Mortgage.Functions;

public class OverpaymentFunctions(UserContext userContext, ISender sender)
{
    [Function("Mortgage_GetOverpayments")]
    public async Task<IActionResult> GetOverpayments([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/overpayments")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetOverpaymentsQuery(id, userContext.UserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_AddOverpayment")]
    public async Task<IActionResult> AddOverpayment([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/overpayments")] HttpRequest request, int id)
    {
        var body = await request.ReadFromJsonAsync<AddOverpaymentRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new AddOverpaymentCommand(id, userContext.UserId, body));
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

        await sender.Send(new UpdateOverpaymentCommand(id, userContext.UserId, overpaymentId, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_DeleteOverpayment")]
    public async Task<IActionResult> DeleteOverpayment([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/{id:int}/overpayments/{overpaymentId:int}")] HttpRequest request, int id, int overpaymentId)
    {
        await sender.Send(new DeleteOverpaymentCommand(id, userContext.UserId, overpaymentId));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_GetOverpaymentStats")]
    public async Task<IActionResult> GetOverpaymentStats([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/overpayment-stats")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetOverpaymentStatsQuery(id, userContext.UserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }
}
