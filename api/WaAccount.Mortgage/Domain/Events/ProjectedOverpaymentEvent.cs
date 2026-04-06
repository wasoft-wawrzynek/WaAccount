namespace WaAccount.Mortgage.Domain.Events;

public sealed class ProjectedOverpaymentEvent(DateTime date, decimal targetMonthlyPayment) : LoanEvent(date)
{
    public override LoanEventType Priority => LoanEventType.ProjectedOverpayment;
    public decimal TargetMonthlyPayment { get; } = targetMonthlyPayment;
}
