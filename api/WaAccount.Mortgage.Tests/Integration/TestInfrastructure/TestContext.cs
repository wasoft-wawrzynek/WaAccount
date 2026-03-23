using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration;

internal sealed class TestContext : IAsyncDisposable
{
    private const string DefaultUserId = "integration-user";

    private readonly ServiceProvider _serviceProvider;
    private readonly IServiceScope _scope;
    private readonly ISender _sender;

    private TestContext(ServiceProvider serviceProvider, IServiceScope scope)
    {
        _serviceProvider = serviceProvider;
        _scope = scope;

        _sender = _scope.ServiceProvider.GetRequiredService<ISender>();
        MortgageFunctions = CreateMortgageFunctions(DefaultUserId);
    }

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

    public MortgageFunctions CreateMortgageFunctions(string? userId)
    {
        var userContext = new UserContext();

        if (!string.IsNullOrWhiteSpace(userId))
        {
            userContext.SetPrincipal(new ClientPrincipal
            {
                UserId = userId,
                UserDetails = $"{userId}@example.com",
                IdentityProvider = "integration-tests",
                UserRoles = ["authenticated"],
                Claims = []
            });
        }

        return new MortgageFunctions(NullLogger<MortgageFunctions>.Instance, userContext, _sender);
    }

    public MortgageFunctionsClient CreateClient(string userId)
    {
        return new MortgageFunctionsClient(CreateMortgageFunctions(userId));
    }

    public async ValueTask DisposeAsync()
    {
        _scope.Dispose();
        await _serviceProvider.DisposeAsync();
    }
}
