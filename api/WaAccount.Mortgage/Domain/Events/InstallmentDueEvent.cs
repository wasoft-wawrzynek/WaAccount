namespace WaAccount.Mortgage.Domain.Events;

public sealed class InstallmentDueEvent(DateTime date, int installmentNumber) : LoanEvent(date)
{
    public override LoanEventType Priority => LoanEventType.InstallmentDue;
    public int InstallmentNumber { get; } = installmentNumber;
}
