using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.DependencyInjection;

namespace WaAccount.Common.Auth;

public class DisabledAuthenticationMiddleware : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var testPrincipal = new ClientPrincipal
        {
            UserId = "test-user-id",
            UserDetails = "test@example.com",
            IdentityProvider = "test",
            UserRoles = new List<string> { "authenticated" },
            Claims = new List<Claim>()
        };

        var userContext = context.InstanceServices.GetRequiredService<UserContext>();
        userContext.SetPrincipal(testPrincipal);

        await next(context);
    }
}
