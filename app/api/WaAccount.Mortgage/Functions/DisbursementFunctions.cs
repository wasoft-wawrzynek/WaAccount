using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Commands;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Queries;

namespace WaAccount.Mortgage.Functions;

public class DisbursementFunctions(UserContext userContext, ISender sender)
{
    [Function("Mortgage_GetDisbursements")]
    public async Task<IActionResult> GetDisbursements([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/{id:int}/disbursements")] HttpRequest request, int id)
    {
        var result = await sender.Send(new GetDisbursementsQuery(id, userContext.UserId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Mortgage_SetDisbursementDate")]
    public async Task<IActionResult> SetDisbursementDate([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "mortgage/{id:int}/disbursements/{disbursementId:int}")] HttpRequest request, int id, int disbursementId)
    {
        var body = await request.ReadFromJsonAsync<SetDisbursementDateRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new SetDisbursementDateCommand(id, userContext.UserId, disbursementId, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }
}
