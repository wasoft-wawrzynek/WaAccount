namespace WaAccount.Mortgage.Domain.Schedule.Events;

public enum LoanEventType
{
    Disbursement = 1,
    InstallmentDue = 2,
    Overpayment = 3,
    InterestRateChange = 4,
}
