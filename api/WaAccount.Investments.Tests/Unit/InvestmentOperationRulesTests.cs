using FluentAssertions;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Helpers;

namespace WaAccount.Investments.Tests.Unit;

public class InvestmentOperationRulesTests
{
    [Fact]
    public void ValidatePayload_WhenMarketValuationWithoutCurrentAccountValue_Throws()
    {
        var action = () => InvestmentOperationRules.ValidatePayload(new OperationPayload(
            Type: InvestmentOperationType.MarketValuationAdjustment,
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
        var destination = CreateAccount(InvestmentAccountKind.MarketValued, "PLN");

        var action = () => InvestmentOperationRules.ValidateAccountKinds(
            InvestmentOperationType.IncomeCredit,
            sourceAccount: null,
            destinationAccount: destination,
            destinationAmount: null);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*must be a capital protected account*");
    }

    [Fact]
    public void ValidateAccountKinds_WhenTransferCurrenciesDifferAndDestinationAmountMissing_Throws()
    {
        var source = CreateAccount(InvestmentAccountKind.CapitalProtected, "PLN");
        var destination = CreateAccount(InvestmentAccountKind.MarketValued, "USD");

        var action = () => InvestmentOperationRules.ValidateAccountKinds(
            InvestmentOperationType.Transfer,
            source,
            destination,
            destinationAmount: null);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount is required when transfer currencies differ*");
    }

    [Fact]
    public void ValidateAccountKinds_WhenTransferCurrenciesAreSameAndDestinationAmountIsProvided_Throws()
    {
        var source = CreateAccount(InvestmentAccountKind.CapitalProtected, "PLN");
        var destination = CreateAccount(InvestmentAccountKind.MarketValued, "PLN");

        var action = () => InvestmentOperationRules.ValidateAccountKinds(
            InvestmentOperationType.Transfer,
            source,
            destination,
            destinationAmount: 123m);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount must be empty when transfer currencies are identical*");
    }

    [Fact]
    public void ValidateAccountKinds_WhenDepositDestinationCurrencyDiffersFromPlnAndDestinationAmountMissing_Throws()
    {
        var destination = CreateAccount(InvestmentAccountKind.MarketValued, "EUR");

        var action = () => InvestmentOperationRules.ValidateAccountKinds(
            InvestmentOperationType.Deposit,
            sourceAccount: null,
            destinationAccount: destination,
            destinationAmount: null);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount is required when deposit destination account currency differs from PLN*");
    }

    [Fact]
    public void ValidateAccountKinds_WhenDepositDestinationCurrencyIsPlnAndDestinationAmountProvided_Throws()
    {
        var destination = CreateAccount(InvestmentAccountKind.CapitalProtected, "PLN");

        var action = () => InvestmentOperationRules.ValidateAccountKinds(
            InvestmentOperationType.Deposit,
            sourceAccount: null,
            destinationAccount: destination,
            destinationAmount: 123m);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*DestinationAmount must be empty when deposit destination account is in PLN*");
    }

    private static InvestmentAccount CreateAccount(InvestmentAccountKind kind, string currencyCode)
    {
        return new InvestmentAccount
        {
            Id = 1,
            UserId = "u1",
            Name = "Test",
            CurrencyCode = currencyCode,
            Kind = kind,
            Liquidity = InvestmentAccountLiquidity.Instant,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
    }
}
