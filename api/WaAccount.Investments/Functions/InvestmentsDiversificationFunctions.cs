using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Investments.Queries;

namespace WaAccount.Investments.Functions;

public class InvestmentsDiversificationFunctions(UserContext userContext, ISender sender)
{
    [Function("Investments_GetDiversification")]
    public async Task<IActionResult> GetDiversification([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/diversification")] HttpRequest request)
    {
        var result = await sender.Send(new GetDiversificationSummaryQuery(userContext.UserId ?? string.Empty));
        return new OkObjectResult(result);
    }
}
