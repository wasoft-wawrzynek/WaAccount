using FluentAssertions;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Helpers;

namespace WaAccount.Investments.Tests.Unit;

public class OperationRulesTests
{
    [Fact]
    public void ValidatePayload_WhenMarketValuationWithoutCurrentAccountValue_Throws()
    {
        var action = () => OperationRules.ValidatePayload(new OperationPayload(
            Type: OperationType.MarketValuationAdjustment,
            Amount: 0m,
            DestinationAmount: null,
            CurrentAccountValue: null,
            Date: DateTime.UtcNow,
            SourceAccountId: null,
            DestinationAccountId: 1,
            InterestYear: null));

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*CurrentAccountValue is required*");
    }

    [Fact]
    public void ValidateAccountKinds_WhenIncomeCreditDestinationIsNotCapitalProtected_Throws()
    {
        var destination = CreateAccount(AccountType.MarketValued, "PLN");

        var action = () => OperationRules.ValidateAccountKinds(
            OperationType.IncomeCredit,
            sourceAccount: null,
            destinationAccount: destination,
            destinationAmount: null);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*must be a capital protected account*");
    }

    [Fact]
    public void ValidateAccountKinds_WhenTransferCurrenciesDifferAndDestinationAmountMissing_Throws()
    {
        var source = CreateAccount(AccountType.CapitalProtected, "PLN");
        var destination = CreateAccount(AccountType.MarketValued, "USD");

        var action = () => OperationRules.ValidateAccountKinds(
            OperationType.Transfer,
            source,
            destination,
            destinationAmount: null);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount is required when transfer currencies differ*");
    }

    [Fact]
    public void ValidateAccountKinds_WhenTransferCurrenciesAreSameAndDestinationAmountIsProvided_Throws()
    {
        var source = CreateAccount(AccountType.CapitalProtected, "PLN");
        var destination = CreateAccount(AccountType.MarketValued, "PLN");

        var action = () => OperationRules.ValidateAccountKinds(
            OperationType.Transfer,
            source,
            destination,
            destinationAmount: 123m);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount must be empty when transfer currencies are identical*");
    }

    [Fact]
    public void ValidateAccountKinds_WhenExternalFlowAccountCurrencyDiffersFromPlnAndDestinationAmountMissing_Throws()
    {
        var destination = CreateAccount(AccountType.MarketValued, "EUR");

        var action = () => OperationRules.ValidateAccountKinds(
            OperationType.ExternalFlow,
            sourceAccount: null,
            destinationAccount: destination,
            destinationAmount: null);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount is required when external-flow account currency differs from PLN*");
    }

    [Fact]
    public void ValidateAccountKinds_WhenExternalFlowAccountCurrencyIsPlnAndDestinationAmountProvided_Throws()
    {
        var destination = CreateAccount(AccountType.CapitalProtected, "PLN");

        var action = () => OperationRules.ValidateAccountKinds(
            OperationType.ExternalFlow,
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
