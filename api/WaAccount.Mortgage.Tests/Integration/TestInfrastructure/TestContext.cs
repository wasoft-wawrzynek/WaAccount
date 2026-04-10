using MediatR;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

namespace WaAccount.Mortgage.Tests.Integration;

internal sealed class TestContext
{
    internal TestContext(ISender sender, string userId)
    {
        var userContext = CreateUserContext(userId);

        Mortgages = new MortgageClient(userContext, sender);
        Disbursements = new DisbursementClient(userContext, sender);
        Overpayments = new OverpaymentClient(userContext, sender);
        Rates = new RateClient(userContext, sender);
        Scenarios = new ScenarioClient(userContext, sender);
        Timeline = new TimelineClient(userContext, sender);
    }

    public MortgageClient Mortgages { get; }
    public DisbursementClient Disbursements { get; }
    public OverpaymentClient Overpayments { get; }
    public RateClient Rates { get; }
    public ScenarioClient Scenarios { get; }
    public TimelineClient Timeline { get; }

    private static UserContext CreateUserContext(string userId)
    {
        var userContext = new UserContext();

        userContext.SetPrincipal(new ClientPrincipal
        {
            UserId = userId,
            UserDetails = $"{userId}@example.com",
            IdentityProvider = "integration-tests",
            UserRoles = ["authenticated"],
            Claims = []
        });

        return userContext;
    }
}
