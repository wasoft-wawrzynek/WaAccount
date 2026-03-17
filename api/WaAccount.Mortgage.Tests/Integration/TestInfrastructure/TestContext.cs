using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using WaAccount.Api.Auth;
using WaAccount.Api.Functions;

namespace WaAccount.Mortgage.Tests.Integration;

internal sealed class TestContext : IAsyncDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly IServiceScope _scope;

    private TestContext(ServiceProvider serviceProvider, IServiceScope scope)
    {
        _serviceProvider = serviceProvider;
        _scope = scope;

        Sender = _scope.ServiceProvider.GetRequiredService<ISender>();
        var userContext = new UserContext();
        userContext.SetPrincipal(new ClientPrincipal
        {
            UserId = "integration-user",
            UserDetails = "integration-user@example.com",
            IdentityProvider = "integration-tests",
            UserRoles = ["authenticated"],
            Claims = []
        });

        MortgageFunctions = new MortgageFunctions(NullLogger<MortgageFunctions>.Instance, userContext, Sender);
    }

    public ISender Sender { get; }
    public MortgageFunctions MortgageFunctions { get; }

    public static TestContext Create(string? databaseName = null)
    {
        var serviceProvider = ServiceProviderFactory.Create(databaseName);
        var scope = serviceProvider.CreateScope();
        return new TestContext(serviceProvider, scope);
    }

    public HttpRequest CreateHttpRequest()
    {
        return new DefaultHttpContext().Request;
    }

    public async ValueTask DisposeAsync()
    {
        _scope.Dispose();
        await _serviceProvider.DisposeAsync();
    }
}
