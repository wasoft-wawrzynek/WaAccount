namespace WaAccount.Mortgage.Domain.Events;

public sealed class GracePeriodEndedEvent(DateTime date) : LoanEvent(date)
{
    public override LoanEventType Priority => LoanEventType.GracePeriodEnded;
}
