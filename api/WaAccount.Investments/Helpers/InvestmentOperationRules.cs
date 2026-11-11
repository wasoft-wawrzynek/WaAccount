using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Helpers;

public sealed record OperationPayload(
    OperationType Type,
    decimal Amount,
    decimal? DestinationAmount,
    decimal? CurrentAccountValue,
    DateTime Date,
    int? SourceAccountId,
    int? DestinationAccountId,
    int? InterestYear);

public static class OperationRules
{
    public static void ValidatePayload(OperationPayload payload)
    {
        if (payload.Date == default)
        {
            throw new InvalidOperationException("Date is required.");
        }

        switch (payload.Type)
        {
            case OperationType.ExternalFlow:
                EnsurePositiveAmount(payload.Amount);

                var hasSourceAccount = payload.SourceAccountId.HasValue;
                var hasDestinationAccount = payload.DestinationAccountId.HasValue;
                if (hasSourceAccount == hasDestinationAccount)
                {
                    throw new InvalidOperationException("External flow requires exactly one of SourceAccountId or DestinationAccountId.");
                }

                EnsureInterestYearEmpty(payload.InterestYear, "external flow");

                if (payload.DestinationAmount.HasValue && payload.DestinationAmount.Value <= 0)
                {
                    throw new InvalidOperationException("DestinationAmount must be greater than 0 when provided.");
                }

                EnsureCurrentAccountValueEmpty(payload.CurrentAccountValue, "external flow");

                break;
            case OperationType.Transfer:
                EnsurePositiveAmount(payload.Amount);
                if (!payload.SourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId is required for transfer operations.");
                }

                if (!payload.DestinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for transfer operations.");
                }

                if (payload.SourceAccountId == payload.DestinationAccountId)
                {
                    throw new InvalidOperationException("Source and destination accounts must be different for transfer operations.");
                }

                EnsureInterestYearEmpty(payload.InterestYear, "transfer");

                if (payload.DestinationAmount.HasValue && payload.DestinationAmount.Value <= 0)
                {
                    throw new InvalidOperationException("DestinationAmount must be greater than 0 when provided.");
                }

                EnsureCurrentAccountValueEmpty(payload.CurrentAccountValue, "transfer");

                break;
            case OperationType.LoanInterestAccrual:
                EnsurePositiveAmount(payload.Amount);
                if (payload.SourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for loan interest accrual operations.");
                }

                if (!payload.DestinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for loan interest accrual operations.");
                }

                EnsureInterestYearEmpty(payload.InterestYear, "loan interest accrual");

                EnsureDestinationAmountEmpty(payload.DestinationAmount, "loan interest accrual");
                EnsureCurrentAccountValueEmpty(payload.CurrentAccountValue, "loan interest accrual");

                break;
            case OperationType.IncomeCredit:
                EnsurePositiveAmount(payload.Amount);
                if (payload.SourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for income credit operations.");
                }

                if (!payload.DestinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for income credit operations.");
                }

                EnsureInterestYearEmpty(payload.InterestYear, "income credit");

                EnsureDestinationAmountEmpty(payload.DestinationAmount, "income credit");
                EnsureCurrentAccountValueEmpty(payload.CurrentAccountValue, "income credit");

                break;
            case OperationType.MarketValuationAdjustment:
                if (payload.SourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for market valuation operations.");
                }

                if (!payload.DestinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for market valuation operations.");
                }

                EnsureInterestYearEmpty(payload.InterestYear, "market valuation");

                if (!payload.CurrentAccountValue.HasValue)
                {
                    throw new InvalidOperationException("CurrentAccountValue is required for market valuation operations.");
                }

                if (payload.CurrentAccountValue.Value < 0)
                {
                    throw new InvalidOperationException("CurrentAccountValue cannot be negative.");
                }

                EnsureDestinationAmountEmpty(payload.DestinationAmount, "market valuation");

                break;
            default:
                throw new InvalidOperationException($"Unsupported operation type '{payload.Type}'.");
        }
    }

    public static void ValidateAccountKinds(
        OperationType type,
        Account? sourceAccount,
        Account? destinationAccount,
        decimal? destinationAmount)
    {
        switch (type)
        {
            case OperationType.ExternalFlow:
                ValidateExternalFlowAccounts(sourceAccount, destinationAccount, destinationAmount);
                break;
            case OperationType.Transfer:
                EnsureTransferAccounts(sourceAccount, destinationAccount);
                EnsureTransferCurrencyAmounts(sourceAccount, destinationAccount, destinationAmount);
                break;
            case OperationType.LoanInterestAccrual:
                EnsureLoan(destinationAccount, "Destination account for loan interest accrual");
                break;
            case OperationType.IncomeCredit:
                EnsureCapitalProtected(destinationAccount, "Destination account for income credit");
                break;
            case OperationType.MarketValuationAdjustment:
                EnsureMarketValued(destinationAccount, "Destination account for market valuation adjustment");
                break;
            default:
                throw new InvalidOperationException($"Unsupported operation type '{type}'.");
        }
    }

    private static void EnsurePositiveAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Amount must be greater than 0.");
        }
    }

    private static void EnsureDestinationAmountEmpty(decimal? destinationAmount, string operationLabel)
    {
        if (destinationAmount.HasValue)
        {
            throw new InvalidOperationException($"DestinationAmount must be empty for {operationLabel} operations.");
        }
    }

    private static void EnsureCurrentAccountValueEmpty(decimal? currentAccountValue, string operationLabel)
    {
        if (currentAccountValue.HasValue)
        {
            throw new InvalidOperationException($"CurrentAccountValue must be empty for {operationLabel} operations.");
        }
    }

    private static void EnsureInterestYearEmpty(int? interestYear, string operationLabel)
    {
        if (interestYear.HasValue)
        {
            throw new InvalidOperationException($"InterestYear must be empty for {operationLabel} operations.");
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

    private static void ValidateExternalFlowAccounts(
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

    private static void EnsureTransferAccounts(Account? sourceAccount, Account? destinationAccount)
    {
        if (sourceAccount is null)
        {
            throw new InvalidOperationException("Source account for transfer is required.");
        }

        if (destinationAccount is null)
        {
            throw new InvalidOperationException("Destination account for transfer is required.");
        }
    }

    private static void EnsureTransferCurrencyAmounts(
        Account? sourceAccount,
        Account? destinationAccount,
        decimal? destinationAmount)
    {
        if (sourceAccount is null || destinationAccount is null)
        {
            return;
        }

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
