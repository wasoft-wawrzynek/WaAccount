using MediatR;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

namespace WaAccount.Mortgage.Tests.Integration;

internal sealed class TestContext
{
    internal TestContext(ISender sender, IUserRepository userRepository, string userId, bool isAdmin = false)
    {
        var userContext = CreateUserContext(userId, isAdmin);

        Mortgages = new MortgageClient(userContext, sender);
        Disbursements = new DisbursementClient(userContext, sender);
        Overpayments = new OverpaymentClient(userContext, sender);
        Rates = new RateClient(userContext, sender);
        Scenarios = new ScenarioClient(userContext, sender);
        Timeline = new TimelineClient(userContext, sender);
        Admin = new AdminClient(userContext, sender, userRepository);
    }

    public MortgageClient Mortgages { get; }
    public DisbursementClient Disbursements { get; }
    public OverpaymentClient Overpayments { get; }
    public RateClient Rates { get; }
    public ScenarioClient Scenarios { get; }
    public TimelineClient Timeline { get; }
    public AdminClient Admin { get; }

    private static UserContext CreateUserContext(string userId, bool isAdmin = false)
    {
        var userContext = new UserContext();
        var roles = isAdmin
            ? new List<string> { "authenticated", "admin" }
            : new List<string> { "authenticated" };

        userContext.SetPrincipal(new ClientPrincipal
        {
            UserId = userId,
            UserDetails = $"{userId}@example.com",
            IdentityProvider = "integration-tests",
            UserRoles = roles,
            Claims = []
        });

        return userContext;
    }
}
