namespace WaAccount.Mortgage.Domain.ScheduleEngine.Events;

public sealed class DisbursementEvent : LoanEvent
{
    public DisbursementEvent(DateTime date, decimal amount) : base(date, priority: 0)
    {
        Amount = amount;
    }

    public decimal Amount { get; }
}
