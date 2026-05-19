using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using WaAccount.Common.Auth;

namespace WaAccount.Common.Middleware;

public class SwaAuthenticationMiddleware : IFunctionsWorkerMiddleware
{
    private const string RoleAssignmentFunctionName = "Common_GetUserRoles";

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        if (string.Equals(context.FunctionDefinition.Name, RoleAssignmentFunctionName, StringComparison.Ordinal))
        {
            await next(context);
            return;
        }

        var request = await context.GetHttpRequestDataAsync();
        if (request == null)
        {
            await next(context);
            return;
        }

        var principal = request.GetClientPrincipal();
        if (principal == null)
        {
            var response = request.CreateResponse(HttpStatusCode.Unauthorized);
            await response.WriteStringAsync("Unauthorized");
            context.GetInvocationResult().Value = response;
            return;
        }

        var userContext = context.InstanceServices.GetRequiredService<UserContext>();
        userContext.SetPrincipal(principal);

        await next(context);
    }
}
