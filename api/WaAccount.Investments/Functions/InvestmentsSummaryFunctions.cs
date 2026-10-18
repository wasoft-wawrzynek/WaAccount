using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Investments.Queries;

namespace WaAccount.Investments.Functions;

public class InvestmentsSummaryFunctions(UserContext userContext, ISender sender)
{
    [Function("Investments_GetSummary")]
    public async Task<IActionResult> GetSummary([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/summary")] HttpRequest request)
    {
        var result = await sender.Send(new GetInvestmentsSummaryQuery(userContext.UserId ?? string.Empty));
        return new OkObjectResult(result);
    }

    [Function("Investments_GetHistory")]
    public async Task<IActionResult> GetHistory([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/history")] HttpRequest request)
    {
        var result = await sender.Send(new GetInvestmentsHistoryQuery(userContext.UserId ?? string.Empty));
        return new OkObjectResult(result);
    }

    [Function("Investments_GetLoans")]
    public async Task<IActionResult> GetLoans([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/loans")] HttpRequest request)
    {
        var result = await sender.Send(new GetLoansQuery(userContext.UserId ?? string.Empty));
        return new OkObjectResult(result);
    }

    [Function("Investments_GetLoanDetails")]
    public async Task<IActionResult> GetLoanDetails([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/loans/{loanId:int}")] HttpRequest request, int loanId)
    {
        var result = await sender.Send(new GetLoanDetailsQuery(userContext.UserId ?? string.Empty, loanId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }
}
