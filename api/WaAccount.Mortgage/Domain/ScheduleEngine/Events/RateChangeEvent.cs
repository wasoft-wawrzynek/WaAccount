namespace WaAccount.Mortgage.Domain.ScheduleEngine.Events;

public sealed class RateChangeEvent(DateTime date, decimal newRate) : LoanEvent(date)
{
    public override LoanEventType Priority => LoanEventType.InterestRateChange;
    public decimal NewAnnualRate { get; } = newRate;
}
