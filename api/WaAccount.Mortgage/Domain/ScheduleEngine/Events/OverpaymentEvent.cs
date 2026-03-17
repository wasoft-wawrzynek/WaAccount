namespace WaAccount.Mortgage.Domain.ScheduleEngine.Events;

public sealed class OverpaymentEvent(DateTime date, decimal amount) : LoanEvent(date)
{
    public override LoanEventType Priority => LoanEventType.Overpayment;
    public decimal Amount { get; } = amount;
}
