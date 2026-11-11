using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Helpers;

public static class OperationRules
{
    public static void ValidateExternalFlowPayload(
        decimal amount,
        decimal? destinationAmount,
        DateTime date,
        int? sourceAccountId,
        int? destinationAccountId)
    {
        EnsureDateProvided(date);
        EnsurePositiveAmount(amount);

        var hasSourceAccount = sourceAccountId.HasValue;
        var hasDestinationAccount = destinationAccountId.HasValue;
        if (hasSourceAccount == hasDestinationAccount)
        {
            throw new InvalidOperationException("External flow requires exactly one of SourceAccountId or DestinationAccountId.");
        }

        if (destinationAmount.HasValue && destinationAmount.Value <= 0)
        {
            throw new InvalidOperationException("DestinationAmount must be greater than 0 when provided.");
        }
    }

    public static void ValidateTransferPayload(
        decimal amount,
        decimal? destinationAmount,
        DateTime date,
        int sourceAccountId,
        int destinationAccountId)
    {
        EnsureDateProvided(date);
        EnsurePositiveAmount(amount);

        if (sourceAccountId <= 0)
        {
            throw new InvalidOperationException("SourceAccountId is required for transfer operations.");
        }

        if (destinationAccountId <= 0)
        {
            throw new InvalidOperationException("DestinationAccountId is required for transfer operations.");
        }

        if (sourceAccountId == destinationAccountId)
        {
            throw new InvalidOperationException("Source and destination accounts must be different for transfer operations.");
        }

        if (destinationAmount.HasValue && destinationAmount.Value <= 0)
        {
            throw new InvalidOperationException("DestinationAmount must be greater than 0 when provided.");
        }
    }

    public static void ValidateIncomeCreditPayload(decimal amount, DateTime date, int destinationAccountId)
    {
        EnsureDateProvided(date);
        EnsurePositiveAmount(amount);

        if (destinationAccountId <= 0)
        {
            throw new InvalidOperationException("DestinationAccountId is required for income credit operations.");
        }
    }

    public static void ValidateLoanInterestAccrualPayload(decimal amount, DateTime date, int destinationAccountId)
    {
        EnsureDateProvided(date);
        EnsurePositiveAmount(amount);

        if (destinationAccountId <= 0)
        {
            throw new InvalidOperationException("DestinationAccountId is required for loan interest accrual operations.");
        }
    }

    public static void ValidateMarketValuationAdjustmentPayload(decimal currentAccountValue, DateTime date, int destinationAccountId)
    {
        EnsureDateProvided(date);

        if (destinationAccountId <= 0)
        {
            throw new InvalidOperationException("DestinationAccountId is required for market valuation operations.");
        }

        if (currentAccountValue < 0)
        {
            throw new InvalidOperationException("CurrentAccountValue cannot be negative.");
        }
    }

    public static void ValidateExternalFlowAccountKinds(
        Account? sourceAccount,
        Account? destinationAccount,
        decimal? destinationAmount)
    {
        var hasSourceAccount = sourceAccount is not null;
        var hasDestinationAccount = destinationAccount is not null;
        if (hasSourceAccount == hasDestinationAccount)
        {
            throw new InvalidOperationException("External flow requires exactly one of source or destination account.");
        }

        if (sourceAccount is not null)
        {
            EnsureNotLoan(sourceAccount, "Source account for external flow");
            EnsureExternalFlowCurrencyAmounts(sourceAccount, destinationAmount);
            return;
        }

        EnsureNotLoan(destinationAccount, "Destination account for external flow");
        EnsureExternalFlowCurrencyAmounts(destinationAccount, destinationAmount);
    }

    public static void ValidateTransferAccountKinds(
        Account? sourceAccount,
        Account? destinationAccount,
        decimal? destinationAmount)
    {
        if (sourceAccount is null)
        {
            throw new InvalidOperationException("Source account for transfer is required.");
        }

        if (destinationAccount is null)
        {
            throw new InvalidOperationException("Destination account for transfer is required.");
        }

        EnsureTransferCurrencyAmounts(sourceAccount, destinationAccount, destinationAmount);
    }

    public static void ValidateLoanInterestAccrualAccountKinds(Account? destinationAccount)
    {
        EnsureLoan(destinationAccount, "Destination account for loan interest accrual");
    }

    public static void ValidateIncomeCreditAccountKinds(Account? destinationAccount)
    {
        EnsureCapitalProtected(destinationAccount, "Destination account for income credit");
    }

    public static void ValidateMarketValuationAdjustmentAccountKinds(Account? destinationAccount)
    {
        EnsureMarketValued(destinationAccount, "Destination account for market valuation adjustment");
    }

    private static void EnsureDateProvided(DateTime date)
    {
        if (date == default)
        {
            throw new InvalidOperationException("Date is required.");
        }
    }

    private static void EnsurePositiveAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Amount must be greater than 0.");
        }
    }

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

    private static void EnsureTransferCurrencyAmounts(
        Account sourceAccount,
        Account destinationAccount,
        decimal? destinationAmount)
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

    private static void EnsureExternalFlowCurrencyAmounts(
        Account? account,
        decimal? destinationAmount)
    {
        if (account is null)
        {
            return;
        }

        var isMainCurrencyAccount = InvestmentsCurrency.IsMainCurrencyCode(account.CurrencyCode);

        if (isMainCurrencyAccount)
        {
            if (destinationAmount.HasValue)
            {
                throw new InvalidOperationException("DestinationAmount must be empty when external-flow account is in PLN.");
            }

            return;
        }

        if (!destinationAmount.HasValue)
        {
            throw new InvalidOperationException("DestinationAmount is required when external-flow account currency differs from PLN.");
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

    private static void EnsureNotLoan(Account? account, string label)
    {
        if (account is null)
        {
            throw new InvalidOperationException($"{label} is required.");
        }

        if (account.AccountType == AccountType.Loan)
        {
            throw new InvalidOperationException($"{label} cannot be a loan account.");
        }
    }
}
