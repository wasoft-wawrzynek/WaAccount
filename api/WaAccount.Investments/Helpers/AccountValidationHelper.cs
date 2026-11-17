using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Helpers;

// TODO: It's an ugly class that should not exist. These validations should be simplified and kept close to the only usages and not squeezed into a helper class
[Obsolete("This class should not exist. These validations should be simplified and kept close to the only usages.")]
internal static class AccountValidationHelper
{
    internal static void ValidateExternalFlowAccounts(Account? sourceAccount, Account? destinationAccount, decimal? destinationAmount)
    {
        var hasSourceAccount = sourceAccount is not null;
        var hasDestinationAccount = destinationAccount is not null;

        if (hasSourceAccount == hasDestinationAccount)
        {
            throw new InvalidOperationException(
                "External flow requires exactly one of source or destination account.");
        }

        if (sourceAccount is not null)
        {
            EnsureNotLoan(sourceAccount, "Source account for external flow");
            EnsureValidCurrencyAmounts(sourceAccount, destinationAmount, isExternalFlow: true);
            return;
        }

        EnsureNotLoan(destinationAccount!, "Destination account for external flow");
        EnsureValidCurrencyAmounts(destinationAccount, destinationAmount, isExternalFlow: true);
    }

    internal static void ValidateTransferAccounts(Account? sourceAccount, Account? destinationAccount, decimal? destinationAmount)
    {
        if (sourceAccount is null)
        {
            throw new InvalidOperationException("Source account for transfer is required.");
        }

        if (destinationAccount is null)
        {
            throw new InvalidOperationException("Destination account for transfer is required.");
        }

        EnsureValidCurrencyAmounts(sourceAccount, destinationAccount, destinationAmount);
    }

    internal static void ValidateLoanInterestAccrualAccount(Account? destinationAccount) => EnsureLoan(destinationAccount, "Destination account for loan interest accrual");

    internal static void ValidateIncomeCreditAccount(Account? destinationAccount) => EnsureCapitalProtected(destinationAccount, "Destination account for income credit");

    internal static void ValidateMarketValuationAdjustmentAccount(Account? destinationAccount) => EnsureMarketValued(destinationAccount, "Destination account for market valuation adjustment");

    private static void EnsureCapitalProtected(Account? account, string label)
    {
        if (account is null)
        {
            throw new InvalidOperationException($"{label} is required.");
        }

        if (account.AccountType != AccountType.CapitalProtected)
        {
            throw new InvalidOperationException($"{label} must be a capital protected account.");
        }
    }

    private static void EnsureMarketValued(Account? account, string label)
    {
        if (account is null)
        {
            throw new InvalidOperationException($"{label} is required.");
        }

        if (account.AccountType != AccountType.MarketValued)
        {
            throw new InvalidOperationException($"{label} must be a market-valued account.");
        }
    }

    private static void EnsureLoan(Account? account, string label)
    {
        if (account is null)
        {
            throw new InvalidOperationException($"{label} is required.");
        }

        if (account.AccountType != AccountType.Loan)
        {
            throw new InvalidOperationException($"{label} must be a loan account.");
        }
    }

    private static void EnsureNotLoan(Account account, string label)
    {
        if (account.AccountType == AccountType.Loan)
        {
            throw new InvalidOperationException($"{label} cannot be a loan account.");
        }
    }

    private static void EnsureValidCurrencyAmounts(Account account, decimal? destinationAmount, bool isExternalFlow = false)
    {
        var isMainCurrency = InvestmentsCurrency.IsMainCurrencyCode(account.CurrencyCode);

        if (isMainCurrency)
        {
            if (destinationAmount.HasValue)
            {
                var message = isExternalFlow
                    ? "DestinationAmount must be empty when external-flow account is in PLN."
                    : "DestinationAmount must be empty when transfer currencies are identical.";
                throw new InvalidOperationException(message);
            }
        }
        else
        {
            if (!destinationAmount.HasValue)
            {
                var message = isExternalFlow
                    ? "DestinationAmount is required when external-flow account currency differs from PLN."
                    : "DestinationAmount is required when transfer currencies differ.";
                throw new InvalidOperationException(message);
            }
        }
    }

    private static void EnsureValidCurrencyAmounts(Account sourceAccount, Account destinationAccount, decimal? destinationAmount)
    {
        var sameCurrency = InvestmentsCurrency.HaveSameCurrencyCodes(
            sourceAccount.CurrencyCode,
            destinationAccount.CurrencyCode);

        if (sameCurrency)
        {
            if (destinationAmount.HasValue)
            {
                throw new InvalidOperationException("DestinationAmount must be empty when transfer currencies are identical.");
            }
            return;
        }

        if (!destinationAmount.HasValue)
        {
            throw new InvalidOperationException("DestinationAmount is required when transfer currencies differ.");
        }
    }
}
