namespace WaAccount.Mortgage.Domain.ScheduleEngine.Events;

public abstract class LoanEvent
{
    protected LoanEvent(DateTime date, int priority)
    {
        Date = date;
        Priority = priority;
    }

    public DateTime Date { get; }
    public int Priority { get; }
}
