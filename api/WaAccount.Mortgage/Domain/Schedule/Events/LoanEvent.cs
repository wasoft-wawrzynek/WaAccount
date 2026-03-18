namespace WaAccount.Mortgage.Domain.Schedule.Events;

public abstract class LoanEvent
{
    protected LoanEvent(DateTime date)
    {
        Date = date;
    }

    public DateTime Date { get; }
    public abstract LoanEventType Priority { get; }
}
