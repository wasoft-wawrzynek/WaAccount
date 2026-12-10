using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Dto;
using FromBodyAttribute = Microsoft.Azure.Functions.Worker.Http.FromBodyAttribute;
using WaAccount.Investments.Queries;

namespace WaAccount.Investments.Functions;

public class InvestmentsAccountFunctions(UserContext userContext, ISender sender)
{
    [Function("Investments_GetAccounts")]
    public async Task<IActionResult> GetAccounts([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/accounts")] HttpRequest request)
    {
        var includeArchivedRaw = request.Query["includeArchived"].FirstOrDefault();
        var includeArchived = bool.TryParse(includeArchivedRaw, out var parsed) && parsed;

        var result = await sender.Send(new GetAccountsQuery(userContext.UserId ?? string.Empty, includeArchived));
        return new OkObjectResult(result);
    }

    [Function("Investments_GetCurrencies")]
    public async Task<IActionResult> GetCurrencies([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/currencies")] HttpRequest request)
    {
        var result = await sender.Send(new GetCurrenciesQuery());
        return new OkObjectResult(result);
    }

    [Function("Investments_GetAccountDetails")]
    public async Task<IActionResult> GetAccountDetails([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/accounts/{accountId:int}")] HttpRequest request, int accountId)
    {
        var result = await sender.Send(new GetAccountDetailsQuery(userContext.UserId ?? string.Empty, accountId));
        return result is null ? new NotFoundResult() : new OkObjectResult(result);
    }

    [Function("Investments_CreateAccount")]
    public async Task<IActionResult> CreateAccount([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/accounts")] HttpRequest request, [FromBody] CreateAccountRequest body)
    {
        var accountId = await sender.Send(new CreateAccountCommand(userContext.UserId ?? string.Empty, userContext.UserName, userContext.IdentityProvider, body));
        return new ObjectResult(accountId) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateAccount")]
    public async Task<IActionResult> UpdateAccount([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/accounts/{accountId:int}")] HttpRequest request, int accountId, [FromBody] UpdateAccountRequest body)
    {
        await sender.Send(new UpdateAccountCommand(accountId, userContext.UserId ?? string.Empty, body));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Investments_ArchiveAccount")]
    public async Task<IActionResult> ArchiveAccount([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/accounts/{accountId:int}/archive")] HttpRequest request, int accountId)
    {
        await sender.Send(new ArchiveAccountCommand(accountId, userContext.UserId ?? string.Empty));
        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }
}
