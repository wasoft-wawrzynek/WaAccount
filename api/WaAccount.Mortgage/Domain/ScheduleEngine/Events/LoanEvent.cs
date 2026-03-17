namespace WaAccount.Mortgage.Domain.ScheduleEngine.Events;

public abstract class LoanEvent
{
    protected LoanEvent(DateTime date)
    {
        Date = date;
    }

    public DateTime Date { get; }
    public abstract LoanEventType Priority { get; }
}
