namespace WaAccount.Mortgage.Domain.Schedule.Events;

public sealed class InstallmentDueEvent(DateTime date, int installmentNumber, bool isGracePeriod, bool endsGracePeriod) : LoanEvent(date)
{
    public override LoanEventType Priority => LoanEventType.InstallmentDue;
    public int InstallmentNumber { get; } = installmentNumber;
    public bool IsGracePeriod { get; } = isGracePeriod;
    public bool EndsGracePeriod { get; } = endsGracePeriod;
}
