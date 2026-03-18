namespace WaAccount.Mortgage.Domain.Events;

public sealed class DisbursementEvent(DateTime date, decimal amount) : LoanEvent(date)
{
    public override LoanEventType Priority => LoanEventType.Disbursement;
    public decimal Amount { get; } = amount;
}
