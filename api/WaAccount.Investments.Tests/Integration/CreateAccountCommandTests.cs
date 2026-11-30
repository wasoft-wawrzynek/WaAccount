using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Queries;

namespace WaAccount.Investments.Tests.Integration;

public class CreateAccountCommandTests
{
    [Fact]
    public async Task Handle_WhenCurrencyIsNotSupported_ThrowsValidationErrorAndCreatesNothing()
    {
        await using var dbContext = CreateSeededDbContext();
        var handler = CreateHandler(dbContext);

        var action = () => handler.Handle(CreateCommand("huf"), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Currency HUF is not supported. Supported currencies: CHF, CZK, DKK, EUR, GBP, JPY, NOK, PLN, SEK, USD.");
        (await dbContext.Accounts.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenCurrencyIsSupported_CreatesAccount()
    {
        await using var dbContext = CreateSeededDbContext();
        var handler = CreateHandler(dbContext);

        var accountId = await handler.Handle(CreateCommand("eur"), CancellationToken.None);

        (await dbContext.Accounts.SingleAsync(item => item.Id == accountId)).CurrencyCode.Should().Be("EUR");
    }

    [Fact]
    public async Task GetCurrencies_ReturnsSeededCurrenciesOrderedByCode()
    {
        await using var dbContext = CreateSeededDbContext();

        var result = await new GetCurrenciesQueryHandler(new CurrencyRepository(dbContext)).Handle(new GetCurrenciesQuery(), CancellationToken.None);

        result.Select(item => item.Code).Should().Equal("CHF", "CZK", "DKK", "EUR", "GBP", "JPY", "NOK", "PLN", "SEK", "USD");
        result.Single(item => item.Code == "PLN").Name.Should().Be("Polish Zloty");
    }

    private static CreateAccountCommandHandler CreateHandler(InvestmentsDbContext dbContext) => new(
        new UserRepository(dbContext),
        new AccountRepository(dbContext),
        new CurrencyRepository(dbContext),
        NullLogger<CreateAccountCommandHandler>.Instance);

    private static CreateAccountCommand CreateCommand(string currencyCode) => new(
        "u1",
        "User One",
        "github",
        new CreateAccountRequest
        {
            Name = "Broker",
            Purpose = string.Empty,
            CurrencyCode = currencyCode,
            Kind = AccountKind.MarketValued,
            Liquidity = AccountLiquidity.Instant,
        });

    private static InvestmentsDbContext CreateSeededDbContext()
    {
        var dbContext = new InvestmentsDbContext(new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);

        // Applies HasData (the Currencies seed) for the in-memory provider.
        dbContext.Database.EnsureCreated();
        return dbContext;
    }
}
