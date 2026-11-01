using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Services;

public static class InvestmentOperationRules
{
    public static InvestmentOperationType ParseType(string type)
    {
        if (!Enum.TryParse<InvestmentOperationType>(type, true, out var parsed))
        {
            throw new InvalidOperationException($"Unsupported operation type '{type}'.");
        }

        return parsed;
    }

    public static void ValidatePayload(
        InvestmentOperationType type,
        decimal amount,
        decimal? destinationAmount,
        decimal? currentAccountValue,
        DateTime date,
        int? sourceAccountId,
        int? destinationAccountId,
        int? interestYear)
    {
        if (date == default)
        {
            throw new InvalidOperationException("Date is required.");
        }

        switch (type)
        {
            case InvestmentOperationType.Deposit:
                EnsurePositiveAmount(amount);
                if (sourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for deposit operations.");
                }

                if (!destinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for deposit operations.");
                }

                if (interestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for deposit operations.");
                }

                EnsureDestinationAmountEmpty(destinationAmount, "deposit");
                EnsureCurrentAccountValueEmpty(currentAccountValue, "deposit");

                break;
            case InvestmentOperationType.Withdrawal:
                EnsurePositiveAmount(amount);
                if (!sourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId is required for withdrawal operations.");
                }

                if (destinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId must be empty for withdrawal operations.");
                }

                if (interestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for withdrawal operations.");
                }

                EnsureDestinationAmountEmpty(destinationAmount, "withdrawal");
                EnsureCurrentAccountValueEmpty(currentAccountValue, "withdrawal");

                break;
            case InvestmentOperationType.LoanDisbursement:
            case InvestmentOperationType.LoanRepayment:
                EnsurePositiveAmount(amount);
                if (!sourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId is required for loan transfer operations.");
                }

                if (!destinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for loan transfer operations.");
                }

                if (sourceAccountId == destinationAccountId)
                {
                    throw new InvalidOperationException("Source and destination accounts must be different for loan transfer operations.");
                }

                if (interestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for loan disbursement and repayment operations.");
                }

                EnsureDestinationAmountEmpty(destinationAmount, "loan transfer");
                EnsureCurrentAccountValueEmpty(currentAccountValue, "loan transfer");

                break;
            case InvestmentOperationType.LoanInterestAccrual:
                EnsurePositiveAmount(amount);
                if (sourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for loan interest accrual operations.");
                }

                if (!destinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for loan interest accrual operations.");
                }

                if (!interestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear is required for loan interest accrual operations.");
                }

                EnsureDestinationAmountEmpty(destinationAmount, "loan interest accrual");
                EnsureCurrentAccountValueEmpty(currentAccountValue, "loan interest accrual");

                break;
            case InvestmentOperationType.IncomeCredit:
                EnsurePositiveAmount(amount);
                if (sourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for income credit operations.");
                }

                if (!destinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for income credit operations.");
                }

                if (interestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for income credit operations.");
                }

                EnsureDestinationAmountEmpty(destinationAmount, "income credit");
                EnsureCurrentAccountValueEmpty(currentAccountValue, "income credit");

                break;
            case InvestmentOperationType.MarketValuationAdjustment:
                if (sourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for market valuation operations.");
                }

                if (!destinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for market valuation operations.");
                }

                if (interestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for market valuation operations.");
                }

                if (!currentAccountValue.HasValue)
                {
                    throw new InvalidOperationException("CurrentAccountValue is required for market valuation operations.");
                }

                if (currentAccountValue.Value < 0)
                {
                    throw new InvalidOperationException("CurrentAccountValue cannot be negative.");
                }

                EnsureDestinationAmountEmpty(destinationAmount, "market valuation");

                break;
            case InvestmentOperationType.Transfer:
                EnsurePositiveAmount(amount);
                if (!sourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId is required for transfer operations.");
                }

                if (!destinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for transfer operations.");
                }

                if (sourceAccountId == destinationAccountId)
                {
                    throw new InvalidOperationException("Source and destination accounts must be different for transfer operations.");
                }

                if (interestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for transfer operations.");
                }

                if (destinationAmount.HasValue && destinationAmount.Value <= 0)
                {
                    throw new InvalidOperationException("DestinationAmount must be greater than 0 when provided.");
                }

                EnsureCurrentAccountValueEmpty(currentAccountValue, "transfer");

                break;
            default:
                throw new InvalidOperationException($"Unsupported operation type '{type}'.");
        }
    }

    public static void ValidateAccountKinds(
        InvestmentOperationType type,
        InvestmentAccount? sourceAccount,
        InvestmentAccount? destinationAccount,
        decimal? destinationAmount)
    {
        switch (type)
        {
            case InvestmentOperationType.Deposit:
                EnsureNotLoan(destinationAccount, "Destination account for deposit");
                break;
            case InvestmentOperationType.Withdrawal:
                EnsureNotLoan(sourceAccount, "Source account for withdrawal");
                break;
            case InvestmentOperationType.LoanDisbursement:
                EnsureNotLoan(sourceAccount, "Source account for loan disbursement");
                EnsureLoan(destinationAccount, "Destination account for loan disbursement");
                break;
            case InvestmentOperationType.LoanRepayment:
                EnsureLoan(sourceAccount, "Source account for loan repayment");
                EnsureNotLoan(destinationAccount, "Destination account for loan repayment");
                break;
            case InvestmentOperationType.LoanInterestAccrual:
                EnsureLoan(destinationAccount, "Destination account for loan interest accrual");
                break;
            case InvestmentOperationType.IncomeCredit:
                EnsureCapitalProtected(destinationAccount, "Destination account for income credit");
                break;
            case InvestmentOperationType.MarketValuationAdjustment:
                EnsureMarketValued(destinationAccount, "Destination account for market valuation adjustment");
                break;
            case InvestmentOperationType.Transfer:
                EnsureNotLoan(sourceAccount, "Source account for transfer");
                EnsureNotLoan(destinationAccount, "Destination account for transfer");
                EnsureTransferCurrencyAmounts(sourceAccount, destinationAccount, destinationAmount);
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

    private static void EnsureCapitalProtected(InvestmentAccount? account, string label)
    {
        if (account is null)
        {
            throw new InvalidOperationException($"{label} is required.");
        }

        if (account.Kind != InvestmentAccountKind.CapitalProtected)
        {
            throw new InvalidOperationException($"{label} must be a capital protected account.");
        }
    }

    private static void EnsureMarketValued(InvestmentAccount? account, string label)
    {
        if (account is null)
        {
            throw new InvalidOperationException($"{label} is required.");
        }

        if (account.Kind != InvestmentAccountKind.MarketValued)
        {
            throw new InvalidOperationException($"{label} must be a market-valued account.");
        }
    }

    private static void EnsureTransferCurrencyAmounts(
        InvestmentAccount? sourceAccount,
        InvestmentAccount? destinationAccount,
        decimal? destinationAmount)
    {
        if (sourceAccount is null || destinationAccount is null)
        {
            return;
        }

        var sameCurrency = string.Equals(
            sourceAccount.CurrencyCode?.Trim(),
            destinationAccount.CurrencyCode?.Trim(),
            StringComparison.OrdinalIgnoreCase);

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

    private static void EnsureLoan(InvestmentAccount? account, string label)
    {
        if (account is null)
        {
            throw new InvalidOperationException($"{label} is required.");
        }

        if (account.Kind != InvestmentAccountKind.Loan)
        {
            throw new InvalidOperationException($"{label} must be a loan account.");
        }
    }

    private static void EnsureNotLoan(InvestmentAccount? account, string label)
    {
        if (account is null)
        {
            throw new InvalidOperationException($"{label} is required.");
        }

        if (account.Kind == InvestmentAccountKind.Loan)
        {
            throw new InvalidOperationException($"{label} cannot be a loan account.");
        }
    }
}
