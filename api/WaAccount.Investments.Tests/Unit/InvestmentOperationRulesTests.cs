using FluentAssertions;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Helpers;

namespace WaAccount.Investments.Tests.Unit;

public class OperationRulesTests
{
    [Fact]
    public void ValidateMarketValuationAdjustmentPayload_WhenCurrentAccountValueIsNegative_Throws()
    {
        var action = () => OperationRules.ValidateMarketValuationAdjustmentPayload(
            currentAccountValue: -1m,
            date: DateTime.UtcNow,
            destinationAccountId: 1);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*CurrentAccountValue cannot be negative*");
    }

    [Fact]
    public void ValidateIncomeCreditAccountKinds_WhenDestinationIsNotCapitalProtected_Throws()
    {
        var destination = CreateAccount(AccountType.MarketValued, "PLN");

        var action = () => OperationRules.ValidateIncomeCreditAccountKinds(destination);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*must be a capital protected account*");
    }

    [Fact]
    public void ValidateTransferAccountKinds_WhenTransferCurrenciesDifferAndDestinationAmountMissing_Throws()
    {
        var source = CreateAccount(AccountType.CapitalProtected, "PLN");
        var destination = CreateAccount(AccountType.MarketValued, "USD");

        var action = () => OperationRules.ValidateTransferAccountKinds(
            source,
            destination,
            destinationAmount: null);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount is required when transfer currencies differ*");
    }

    [Fact]
    public void ValidateTransferAccountKinds_WhenTransferCurrenciesAreSameAndDestinationAmountIsProvided_Throws()
    {
        var source = CreateAccount(AccountType.CapitalProtected, "PLN");
        var destination = CreateAccount(AccountType.MarketValued, "PLN");

        var action = () => OperationRules.ValidateTransferAccountKinds(
            source,
            destination,
            destinationAmount: 123m);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount must be empty when transfer currencies are identical*");
    }

    [Fact]
    public void ValidateExternalFlowAccountKinds_WhenExternalFlowCurrencyDiffersFromPlnAndDestinationAmountMissing_Throws()
    {
        var destination = CreateAccount(AccountType.MarketValued, "EUR");

        var action = () => OperationRules.ValidateExternalFlowAccountKinds(
            sourceAccount: null,
            destinationAccount: destination,
            destinationAmount: null);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount is required when external-flow account currency differs from PLN*");
    }

    [Fact]
    public void ValidateExternalFlowAccountKinds_WhenExternalFlowCurrencyIsPlnAndDestinationAmountProvided_Throws()
    {
        var destination = CreateAccount(AccountType.CapitalProtected, "PLN");

        var action = () => OperationRules.ValidateExternalFlowAccountKinds(
            sourceAccount: null,
            destinationAccount: destination,
            destinationAmount: 123m);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount must be empty when external-flow account is in PLN*");
    }

    private static Account CreateAccount(AccountType kind, string currencyCode)
    {
        return new Account
        {
            Id = 1,
            UserId = "u1",
            Name = "Test",
            Description = string.Empty,
            CurrencyCode = currencyCode,
            AccountType = kind,
            Liquidity = Liquidity.Instant,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
    }
}
