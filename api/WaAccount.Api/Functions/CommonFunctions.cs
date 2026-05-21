using MediatR;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using WaAccount.Common.Auth;

namespace WaAccount.Api.Functions;

public class CommonFunctions(ILogger<CommonFunctions> logger, UserContext userContext, IPublisher publisher)
{
    [Function("Common_Ping")]
    public async Task<HttpResponseData> Ping([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "ping")] HttpRequestData request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}.", nameof(Ping), userContext.UserId);

        var response = request.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync("Alive!");
        return response;
    }

    [Function("Common_GetUserRoles")]
    public async Task<HttpResponseData> GetUserRoles([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = "auth/roles")] HttpRequestData request)
    {
        var principal = request.GetClientPrincipal();
        if (principal == null)
        {
            logger.LogWarning("{FunctionName} was called without x-ms-client-principal header. Returning no roles.", nameof(GetUserRoles));

            var unauthorizedResponse = request.CreateResponse(HttpStatusCode.OK);
            await unauthorizedResponse.WriteAsJsonAsync(Array.Empty<string>());
            return unauthorizedResponse;
        }

        await publisher.Publish(new UserAuthenticatedNotification(principal.UserId!, principal.UserDetails ?? string.Empty, principal.IdentityProvider ?? string.Empty));

        // TODO: Just the simplest possible implementation for demo purposes. In real world, roles should be stored in a database and fetched based on the user id or email.
        var roles = new List<string> { "degiro", "invoices", "mortgage" };
        if (principal.UserDetails == "pawel.wawrzynek@gmail.com")
        {
            roles.Add("admin");
        }

        var response = request.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(roles.ToArray());
        return response;
    }
}
