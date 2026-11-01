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
        DateTime date,
        int? sourceAccountId,
        int? destinationAccountId,
        int? interestYear)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Amount must be greater than 0.");
        }

        if (date == default)
        {
            throw new InvalidOperationException("Date is required.");
        }

        switch (type)
        {
            case InvestmentOperationType.Deposit:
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

                break;
            case InvestmentOperationType.Withdrawal:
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

                break;
            case InvestmentOperationType.LoanDisbursement:
            case InvestmentOperationType.LoanRepayment:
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

                break;
            case InvestmentOperationType.LoanInterestAccrual:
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

                break;
            default:
                throw new InvalidOperationException($"Unsupported operation type '{type}'.");
        }
    }

    public static void ValidateAccountKinds(
        InvestmentOperationType type,
        InvestmentAccount? sourceAccount,
        InvestmentAccount? destinationAccount)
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
            default:
                throw new InvalidOperationException($"Unsupported operation type '{type}'.");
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
