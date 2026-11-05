using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Helpers;

public sealed record OperationPayload(
    InvestmentOperationType Type,
    decimal Amount,
    decimal? DestinationAmount,
    decimal? CurrentAccountValue,
    DateTime Date,
    int? SourceAccountId,
    int? DestinationAccountId,
    int? InterestYear);

public static class InvestmentOperationRules
{
    public static void ValidatePayload(OperationPayload payload)
    {
        if (payload.Date == default)
        {
            throw new InvalidOperationException("Date is required.");
        }

        switch (payload.Type)
        {
            case InvestmentOperationType.Deposit:
                EnsurePositiveAmount(payload.Amount);
                if (payload.SourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for deposit operations.");
                }

                if (!payload.DestinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for deposit operations.");
                }

                if (payload.InterestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for deposit operations.");
                }

                if (payload.DestinationAmount.HasValue && payload.DestinationAmount.Value <= 0)
                {
                    throw new InvalidOperationException("DestinationAmount must be greater than 0 when provided.");
                }

                EnsureCurrentAccountValueEmpty(payload.CurrentAccountValue, "deposit");

                break;
            case InvestmentOperationType.Withdrawal:
                EnsurePositiveAmount(payload.Amount);
                if (!payload.SourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId is required for withdrawal operations.");
                }

                if (payload.DestinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId must be empty for withdrawal operations.");
                }

                if (payload.InterestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for withdrawal operations.");
                }

                EnsureDestinationAmountEmpty(payload.DestinationAmount, "withdrawal");
                EnsureCurrentAccountValueEmpty(payload.CurrentAccountValue, "withdrawal");

                break;
            case InvestmentOperationType.LoanDisbursement:
            case InvestmentOperationType.LoanRepayment:
                EnsurePositiveAmount(payload.Amount);
                if (!payload.SourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId is required for loan transfer operations.");
                }

                if (!payload.DestinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for loan transfer operations.");
                }

                if (payload.SourceAccountId == payload.DestinationAccountId)
                {
                    throw new InvalidOperationException("Source and destination accounts must be different for loan transfer operations.");
                }

                if (payload.InterestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for loan disbursement and repayment operations.");
                }

                EnsureDestinationAmountEmpty(payload.DestinationAmount, "loan transfer");
                EnsureCurrentAccountValueEmpty(payload.CurrentAccountValue, "loan transfer");

                break;
            case InvestmentOperationType.LoanInterestAccrual:
                EnsurePositiveAmount(payload.Amount);
                if (payload.SourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for loan interest accrual operations.");
                }

                if (!payload.DestinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for loan interest accrual operations.");
                }

                if (!payload.InterestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear is required for loan interest accrual operations.");
                }

                EnsureDestinationAmountEmpty(payload.DestinationAmount, "loan interest accrual");
                EnsureCurrentAccountValueEmpty(payload.CurrentAccountValue, "loan interest accrual");

                break;
            case InvestmentOperationType.IncomeCredit:
                EnsurePositiveAmount(payload.Amount);
                if (payload.SourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for income credit operations.");
                }

                if (!payload.DestinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for income credit operations.");
                }

                if (payload.InterestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for income credit operations.");
                }

                EnsureDestinationAmountEmpty(payload.DestinationAmount, "income credit");
                EnsureCurrentAccountValueEmpty(payload.CurrentAccountValue, "income credit");

                break;
            case InvestmentOperationType.MarketValuationAdjustment:
                if (payload.SourceAccountId.HasValue)
                {
                    throw new InvalidOperationException("SourceAccountId must be empty for market valuation operations.");
                }

                if (!payload.DestinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("DestinationAccountId is required for market valuation operations.");
                }

                if (payload.InterestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for market valuation operations.");
                }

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
            case InvestmentOperationType.Transfer:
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

                if (payload.InterestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for transfer operations.");
                }

                if (payload.DestinationAmount.HasValue && payload.DestinationAmount.Value <= 0)
                {
                    throw new InvalidOperationException("DestinationAmount must be greater than 0 when provided.");
                }

                EnsureCurrentAccountValueEmpty(payload.CurrentAccountValue, "transfer");

                break;
            default:
                throw new InvalidOperationException($"Unsupported operation type '{payload.Type}'.");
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
                EnsureDepositCurrencyAmounts(destinationAccount, destinationAmount);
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

    private static void EnsureDepositCurrencyAmounts(
        InvestmentAccount? destinationAccount,
        decimal? destinationAmount)
    {
        if (destinationAccount is null)
        {
            return;
        }

        var isMainCurrencyDestination = InvestmentsCurrency.IsMainCurrencyCode(destinationAccount.CurrencyCode);

        if (isMainCurrencyDestination)
        {
            if (destinationAmount.HasValue)
            {
                throw new InvalidOperationException("DestinationAmount must be empty when deposit destination account is in PLN.");
            }

            return;
        }

        if (!destinationAmount.HasValue)
        {
            throw new InvalidOperationException("DestinationAmount is required when deposit destination account currency differs from PLN.");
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
