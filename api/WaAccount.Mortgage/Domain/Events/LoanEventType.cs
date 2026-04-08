namespace WaAccount.Mortgage.Domain.Events;

public enum LoanEventType
{
    InstallmentDue = 1,
    Disbursement = 2,
    Overpayment = 3,
    InterestRateChange = 4,
    GracePeriodEnded = 5,
    ProjectedOverpayment = 6,
}
