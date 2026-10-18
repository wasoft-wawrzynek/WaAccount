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
    [Function("Investments_CreateOperation")]
    public async Task<IActionResult> CreateOperation([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/operations")] HttpRequest request)
    {
        var body = await request.ReadFromJsonAsync<CreateOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        var operationId = await sender.Send(new CreateOperationCommand(userContext.UserId ?? string.Empty, body));
        return new ObjectResult(operationId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateOperation")]
    public async Task<IActionResult> UpdateOperation([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/operations/{operationId:int}")] HttpRequest request, int operationId)
    {
        var body = await request.ReadFromJsonAsync<UpdateOperationRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new UpdateOperationCommand(operationId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_DeleteOperation")]
    public async Task<IActionResult> DeleteOperation([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "investments/operations/{operationId:int}")] HttpRequest request, int operationId)
    {
        await sender.Send(new DeleteOperationCommand(operationId, userContext.UserId ?? string.Empty));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }
}
