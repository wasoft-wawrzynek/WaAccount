using MediatR;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Functions;
using WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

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

    public MortgageFunctions CreateMortgageFunctions(string? userId) => new(CreateUserContext(userId), _sender);

    public DisbursementFunctions CreateDisbursementFunctions(string? userId) => new(CreateUserContext(userId), _sender);

    public OverpaymentFunctions CreateOverpaymentFunctions(string? userId) => new(CreateUserContext(userId), _sender);

    public RateFunctions CreateRateFunctions(string? userId) => new(CreateUserContext(userId), _sender);

    public ScenarioFunctions CreateScenarioFunctions(string? userId) => new(CreateUserContext(userId), _sender);

    public TimelineFunctions CreateTimelineFunctions(string? userId) => new(CreateUserContext(userId), _sender);

    public MortgageClient CreateMortgageClient(string? userId) => new(CreateMortgageFunctions(userId));

    public DisbursementClient CreateDisbursementClient(string? userId) => new(CreateDisbursementFunctions(userId));

    public OverpaymentClient CreateOverpaymentClient(string? userId) => new(CreateOverpaymentFunctions(userId));

    public RateClient CreateRateClient(string? userId) => new(CreateRateFunctions(userId));

    public ScenarioClient CreateScenarioClient(string? userId) => new(CreateScenarioFunctions(userId));

    public TimelineClient CreateTimelineClient(string? userId) => new(CreateTimelineFunctions(userId));

    private static UserContext CreateUserContext(string? userId)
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

        return userContext;
    }

    public async ValueTask DisposeAsync()
    {
        _scope.Dispose();
        await _serviceProvider.DisposeAsync();
    }
}
