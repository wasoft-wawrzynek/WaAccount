using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Functions;

public class InvestmentsLoanFunctions(UserContext userContext, ISender sender)
{
    [Function("Investments_CreateLoan")]
    public async Task<IActionResult> CreateLoan([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/loans")] HttpRequest request)
    {
        var body = await request.ReadFromJsonAsync<CreateLoanRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        var loanId = await sender.Send(new CreateLoanCommand(userContext.UserId ?? string.Empty, userContext.UserName, userContext.IdentityProvider, body));
        return new ObjectResult(loanId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateLoan")]
    public async Task<IActionResult> UpdateLoan([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/loans/{loanId:int}")] HttpRequest request, int loanId)
    {
        var body = await request.ReadFromJsonAsync<UpdateLoanRequest>();
        if (body is null)
        {
            return new BadRequestObjectResult("Invalid request body.");
        }

        await sender.Send(new UpdateLoanCommand(loanId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_DeleteLoan")]
    public async Task<IActionResult> DeleteLoan([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "investments/loans/{loanId:int}")] HttpRequest request, int loanId)
    {
        await sender.Send(new DeleteLoanCommand(loanId, userContext.UserId ?? string.Empty));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }
}
