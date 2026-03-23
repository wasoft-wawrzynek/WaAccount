namespace WaAccount.Mortgage.Domain.Events;

public enum LoanEventType
{
    Disbursement = 1,
    InstallmentDue = 2,
    Overpayment = 3,
    InterestRateChange = 4,
    GracePeriodEnded = 5,
}
