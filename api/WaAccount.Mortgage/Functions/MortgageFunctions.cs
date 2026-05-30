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
    [Function("Mortgage_GetMortgages")]
    public async Task<IActionResult> GetMortgages([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage")] HttpRequest request)
    {
        var result = await sender.Send(new GetMortgagesQuery(userContext.UserId));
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

        var mortgageId = await sender.Send(new CreateMortgageCommand(userContext.UserId, userContext.UserEmail, userContext.IdentityProvider, body));
        return new ObjectResult(mortgageId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Mortgage_ShareMortgage")]
    public async Task<IActionResult> ShareMortgage([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/{id:int}/share")] HttpRequest request, int id)
    {
        var body = await request.ReadFromJsonAsync<ShareMortgageRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new ShareMortgageCommand(id, userContext.UserId, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }
}
