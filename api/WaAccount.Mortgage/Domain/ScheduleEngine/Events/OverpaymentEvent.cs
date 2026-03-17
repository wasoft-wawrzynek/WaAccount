namespace WaAccount.Mortgage.Domain.ScheduleEngine.Events;

public sealed class OverpaymentEvent : LoanEvent
{
    public OverpaymentEvent(DateTime date, decimal amount) : base(date, priority: 2)
    {
        Amount = amount;
    }

    public decimal Amount { get; }
}
