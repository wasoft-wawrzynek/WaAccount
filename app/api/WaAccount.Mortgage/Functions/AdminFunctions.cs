using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Commands;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Extensions;
using WaAccount.Mortgage.Queries;

namespace WaAccount.Mortgage.Functions;

public class AdminFunctions(ILogger<AdminFunctions> logger, UserContext userContext, ISender sender, IUserRepository userRepository)
{
    [Function("Mortgage_GetAllUsersAdmin")]
    public async Task<IActionResult> GetAllUsers([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/admin/users")] HttpRequest request)
    {
        if (!await IsAdminAsync())
        {
            logger.LogWarning("Unauthorized admin access attempt by user {UserId}.", userContext.UserId);
            return new StatusCodeResult(StatusCodes.Status403Forbidden);
        }

        var filter = request.Query["filter"].FirstOrDefault();
        var skip = int.TryParse(request.Query["skip"], out var s) ? Math.Max(s, 0) : 0;
        var take = int.TryParse(request.Query["take"], out var t) ? t : 20;
        take = Math.Clamp(take, 1, 100);

        var result = await sender.Send(new GetAllUsersAdminQuery(filter, skip, take));
        logger.LogInformation("Admin {UserId} retrieved {Count}/{Total} users (skip={Skip}, filter={Filter}).", userContext.UserId, result.Items.Count, result.TotalCount, skip, filter);

        return new OkObjectResult(result);
    }

    [Function("Mortgage_GetUserAdmin")]
    public async Task<IActionResult> GetUser([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/admin/users/{userId}")] HttpRequest request, string userId)
    {
        if (!await IsAdminAsync())
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetUserAdminQuery(userId));
        if (result is null)
            return new NotFoundResult();

        return new OkObjectResult(result);
    }

    [Function("Mortgage_GetUserMortgages")]
    public async Task<IActionResult> GetUserMortgages([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "mortgage/admin/users/{userId}/mortgages")] HttpRequest request, string userId)
    {
        if (!await IsAdminAsync())
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var filter = request.Query["filter"].FirstOrDefault();
        var result = await sender.Send(new GetUserMortgagesQuery(userId, filter));
        return new OkObjectResult(result);
    }

    [Function("Mortgage_AssignMortgageToUser")]
    public async Task<IActionResult> AssignMortgage([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mortgage/admin/users/{userId}/mortgages/{mortgageId:int}")] HttpRequest request, string userId, int mortgageId)
    {
        if (!await IsAdminAsync())
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        await sender.Send(new AddMortgageAccessCommand(mortgageId, userId));
        logger.LogInformation("Admin {AdminId} assigned mortgage {MortgageId} to user {UserId}.", userContext.UserId, mortgageId, userId);

        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }

    [Function("Mortgage_UnassignMortgageFromUser")]
    public async Task<IActionResult> UnassignMortgage([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "mortgage/admin/users/{userId}/mortgages/{mortgageId:int}")] HttpRequest request, string userId, int mortgageId)
    {
        if (!await IsAdminAsync())
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        await sender.Send(new RemoveMortgageAccessCommand(mortgageId, userId));
        logger.LogInformation("Admin {AdminId} unassigned mortgage {MortgageId} from user {UserId}.", userContext.UserId, mortgageId, userId);

        return new StatusCodeResult(StatusCodes.Status204NoContent);
    }
    
    private async Task<bool> IsAdminAsync()
    {
        var user = await userRepository.GetByIdAsync(userContext.UserId!);
        return user?.IsAdmin == true;
    }
}
