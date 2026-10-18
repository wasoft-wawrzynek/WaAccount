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

    public static void ValidatePayload(InvestmentOperationType type, decimal amount, DateTime date, int? loanId, int? interestYear)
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
            case InvestmentOperationType.Withdrawal:
                if (loanId.HasValue)
                {
                    throw new InvalidOperationException("LoanId must be empty for deposit and withdrawal operations.");
                }

                if (interestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for deposit and withdrawal operations.");
                }

                break;
            case InvestmentOperationType.LoanDisbursement:
            case InvestmentOperationType.LoanRepayment:
                if (!loanId.HasValue)
                {
                    throw new InvalidOperationException("LoanId is required for loan operations.");
                }

                if (interestYear.HasValue)
                {
                    throw new InvalidOperationException("InterestYear must be empty for loan disbursement and repayment operations.");
                }

                break;
            case InvestmentOperationType.LoanInterestAccrual:
                if (!loanId.HasValue)
                {
                    throw new InvalidOperationException("LoanId is required for loan interest accrual operations.");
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
}
