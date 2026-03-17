namespace WaAccount.Mortgage.Domain.ScheduleEngine.Events;

public sealed class InterestRateChangeEvent(DateTime date, decimal newWiborRate) : LoanEvent(date)
{
    public override LoanEventType Priority => LoanEventType.InterestRateChange;
    public decimal NewWiborRate { get; } = newWiborRate;
}
