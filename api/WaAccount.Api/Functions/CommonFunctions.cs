using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using WaAccount.Api.Auth;

namespace WaAccount.Api.Functions;

public class CommonFunctions(ILogger<InvestmentsFunctions> logger, UserContext userContext)
{
    [Function("Ping")]
    public async Task<HttpResponseData> Ping([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "ping")] HttpRequestData request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}.", nameof(Ping), userContext.UserId);

        var response = request.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync("Alive!");
        return response;
    }
}