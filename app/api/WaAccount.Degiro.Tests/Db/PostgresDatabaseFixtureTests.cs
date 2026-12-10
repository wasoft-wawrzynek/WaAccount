using FluentAssertions;
using WaAccount.TestSupport;

namespace WaAccount.Degiro.Tests.Db;

/// <summary>
/// The fixture lives in WaAccount.TestSupport, which has no test project of its own. No Postgres is needed: port 1 on localhost refuses at once.
/// </summary>
public class PostgresDatabaseFixtureTests
{
    private const string UnreachableServer = "Host=localhost;Port=1;Database=postgres;Username=postgres;Password=postgres;Timeout=2";

    [Fact]
    public async Task Without_the_required_flag_a_missing_variable_skips_the_Db_tests()
    {
        var fixture = PostgresDatabaseFixture.WithVariables(Variables(connection: null, required: null));

        await fixture.InitializeAsync();

        fixture.SkipReason.Should().Contain(PostgresDatabaseFixture.EnvironmentVariable);
    }

    [Fact]
    public async Task Without_the_required_flag_an_unreachable_server_skips_the_Db_tests()
    {
        var fixture = PostgresDatabaseFixture.WithVariables(Variables(UnreachableServer, required: "false"));

        await fixture.InitializeAsync();

        fixture.SkipReason.Should().Contain("Cannot reach Postgres");
    }

    [Fact]
    public async Task With_the_required_flag_a_missing_variable_fails_the_Db_tests()
    {
        var fixture = PostgresDatabaseFixture.WithVariables(Variables(connection: null, required: "true"));

        var initialize = fixture.InitializeAsync;

        (await initialize.Should().ThrowAsync<InvalidOperationException>()).WithMessage($"*{PostgresDatabaseFixture.EnvironmentVariable} is not set*");
    }

    [Fact]
    public async Task With_the_required_flag_an_unreachable_server_fails_the_Db_tests()
    {
        var fixture = PostgresDatabaseFixture.WithVariables(Variables(UnreachableServer, required: "TRUE"));

        var initialize = fixture.InitializeAsync;

        (await initialize.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*Cannot reach Postgres at localhost:1*");
    }

    private static Func<string, string?> Variables(string? connection, string? required) => name => name switch
    {
        PostgresDatabaseFixture.EnvironmentVariable => connection,
        PostgresDatabaseFixture.RequiredVariable => required,
        _ => null
    };
}
