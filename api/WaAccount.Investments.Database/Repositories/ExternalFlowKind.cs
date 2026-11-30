namespace WaAccount.Investments.Database.Repositories;

/// <summary>Money entering or leaving the user's own (non-loan) accounts, as shown in the external-flows list.</summary>
public enum ExternalFlowKind
{
    /// <summary>ExternalFlow operation with a positive external entry.</summary>
    Deposit,

    /// <summary>ExternalFlow operation with a negative external entry.</summary>
    Withdrawal,

    /// <summary>Transfer from a non-loan account into a loan account.</summary>
    LoanDisbursement,

    /// <summary>Transfer from a loan account into a non-loan account.</summary>
    LoanRepayment,
}
