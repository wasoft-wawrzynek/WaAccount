namespace WaAccount.Mortgage.Domain.ScheduleEngine.Events;

public sealed class InterestRateChangeEvent : LoanEvent
{
    public InterestRateChangeEvent(DateTime date, decimal newWiborRate) : base(date, priority: 3)
    {
        NewWiborRate = newWiborRate;
    }

    public decimal NewWiborRate { get; }
}
