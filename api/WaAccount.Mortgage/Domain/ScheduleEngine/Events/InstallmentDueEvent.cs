namespace WaAccount.Mortgage.Domain.ScheduleEngine.Events;

public sealed class InstallmentDueEvent : LoanEvent
{
    public InstallmentDueEvent(DateTime date, int installmentNumber) : base(date, priority: 1)
    {
        InstallmentNumber = installmentNumber;
    }

    public int InstallmentNumber { get; }
}
