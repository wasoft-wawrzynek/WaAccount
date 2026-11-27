using FluentAssertions;
using FluentValidation.Results;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Validators;

namespace WaAccount.Investments.Tests.Unit;

public class AccountAndLoanRequestValidatorTests
{
    [Fact]
    public void CreateAccountValidator_WhenRequestIsValid_ReturnsNoErrors()
    {
        var result = new CreateAccountRequestValidator().Validate(ValidCreateAccountRequest());

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateAccountValidator_WhenNameIsBlank_ReturnsError(string name)
    {
        var request = ValidCreateAccountRequest();
        request.Name = name;

        Errors(new CreateAccountRequestValidator().Validate(request)).Should().Equal("Account name is required.");
    }

    [Fact]
    public void CreateAccountValidator_WhenNameOrPurposeIsTooLong_ReturnsErrors()
    {
        var request = ValidCreateAccountRequest();
        request.Name = new string('a', 121);
        request.Purpose = new string('a', 501);

        Errors(new CreateAccountRequestValidator().Validate(request)).Should().Equal(
            "Account name cannot be longer than 120 characters.",
            "Purpose cannot be longer than 500 characters.");
    }

    [Theory]
    [InlineData("PL")]
    [InlineData("PLNX")]
    [InlineData("")]
    public void CreateAccountValidator_WhenCurrencyCodeIsNotThreeLetters_ReturnsError(string currencyCode)
    {
        var request = ValidCreateAccountRequest();
        request.CurrencyCode = currencyCode;

        Errors(new CreateAccountRequestValidator().Validate(request)).Should().Equal("CurrencyCode must be a 3-letter ISO code.");
    }

    [Fact]
    public void CreateAccountValidator_WhenKindOrLiquidityIsUnknown_ReturnsErrors()
    {
        var request = ValidCreateAccountRequest();
        request.Kind = (AccountKind)99;
        request.Liquidity = (AccountLiquidity)99;

        Errors(new CreateAccountRequestValidator().Validate(request)).Should().Equal(
            "Unsupported account kind.",
            "Unsupported account liquidity.");
    }

    [Fact]
    public void CreateAccountValidator_WhenKindIsLoan_ReturnsError()
    {
        var request = ValidCreateAccountRequest();
        request.Kind = AccountKind.Loan;

        Errors(new CreateAccountRequestValidator().Validate(request)).Should().Equal("Loan accounts can only be created as loans.");
    }

    [Fact]
    public void UpdateAccountValidator_WhenKindIsLoan_ReturnsNoErrors()
    {
        // Editing an existing loan account sends its Loan kind back; the handler decides whether the kind may change.
        var request = new UpdateAccountRequest { Name = "Loan", CurrencyCode = "PLN", Kind = AccountKind.Loan, Liquidity = AccountLiquidity.Delayed };

        new UpdateAccountRequestValidator().Validate(request).IsValid.Should().BeTrue();
    }

    [Fact]
    public void UpdateAccountValidator_WhenNameIsBlankAndCurrencyIsInvalid_ReturnsErrors()
    {
        var request = new UpdateAccountRequest { Name = " ", CurrencyCode = "P", Kind = AccountKind.CapitalProtected, Liquidity = AccountLiquidity.Instant };

        Errors(new UpdateAccountRequestValidator().Validate(request)).Should().Equal(
            "Account name is required.",
            "CurrencyCode must be a 3-letter ISO code.");
    }

    [Fact]
    public void CreateLoanValidator_WhenNameIsBlank_ReturnsError()
    {
        Errors(new CreateLoanRequestValidator().Validate(new CreateLoanRequest { Name = " " })).Should().Equal("Loan name is required.");
    }

    [Fact]
    public void UpdateLoanValidator_WhenNameOrPurposeIsTooLong_ReturnsErrors()
    {
        var request = new UpdateLoanRequest { Name = new string('a', 121), Purpose = new string('a', 501) };

        Errors(new UpdateLoanRequestValidator().Validate(request)).Should().Equal(
            "Loan name cannot be longer than 120 characters.",
            "Purpose cannot be longer than 500 characters.");
    }

    private static CreateAccountRequest ValidCreateAccountRequest() => new()
    {
        Name = "Broker",
        Purpose = "Long-term savings",
        CurrencyCode = "PLN",
        Kind = AccountKind.MarketValued,
        Liquidity = AccountLiquidity.Instant,
    };

    private static IEnumerable<string> Errors(ValidationResult result) => result.Errors.Select(item => item.ErrorMessage);
}
