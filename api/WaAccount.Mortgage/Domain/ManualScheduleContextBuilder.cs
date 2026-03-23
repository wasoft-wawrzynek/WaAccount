using WaAccount.Mortgage.Domain.Models;
using WaAccount.Mortgage.Extensions;

namespace WaAccount.Mortgage.Domain;

public interface IManualScheduleContextBuilder : IScheduleContextBuilder
{
    /// <summary>
    /// Sets the loan terms used to build the schedule context.
    /// </summary>
    IManualScheduleContextBuilder WithLoanTerms(int installments, int graceMonths, int paymentDay);

    /// <summary>
    /// Adds an interest rate change to the schedule context.
    /// </summary>
    IManualScheduleContextBuilder AddInterestRateChange(DateTime effectiveDate, decimal annualInterestRate);

    /// <summary>
    /// Adds a disbursement to the schedule context.
    /// </summary>
    IManualScheduleContextBuilder AddDisbursement(DateTime date, decimal amount);

    /// <summary>
    /// Adds an overpayment to the schedule context.
    /// </summary>
    IManualScheduleContextBuilder AddOverpayment(DateTime date, decimal amount);
}

internal sealed class ManualScheduleContextBuilder : IManualScheduleContextBuilder
{
    private int _totalInstallments;
    private int _gracePeriodMonths;
    private int _installmentDay;

    private readonly List<Disbursement> _disbursements = [];
    private readonly List<InterestRateChange> _interestRateChanges = [];
    private readonly List<Overpayment> _overpayments = [];

    public IManualScheduleContextBuilder WithLoanTerms(int installments, int graceMonths, int paymentDay)
    {
        _totalInstallments = installments;
        _gracePeriodMonths = graceMonths;
        _installmentDay = paymentDay;
        return this;
    }

    public IManualScheduleContextBuilder AddInterestRateChange(DateTime effectiveDate, decimal annualInterestRate)
    {
        _interestRateChanges.Add(new InterestRateChange(effectiveDate.Normalize(), annualInterestRate));
        return this;
    }

    public IManualScheduleContextBuilder AddDisbursement(DateTime date, decimal amount)
    {
        _disbursements.Add(new Disbursement(date.Normalize(), amount));

        return this;
    }

    public IManualScheduleContextBuilder AddOverpayment(DateTime date, decimal amount)
    {
        _overpayments.Add(new Overpayment(date.Normalize(), amount));

        return this;
    }

    public ScheduleContext Build()
    {
        Validate();

        return new ScheduleContext
        {
            TotalInstallments = _totalInstallments,
            GracePeriodMonths = _gracePeriodMonths,
            InstallmentDay = _installmentDay,
            Disbursements = _disbursements.OrderBy(disbursement => disbursement.Date).ToList(),
            InterestRateChanges = _interestRateChanges.OrderBy(change => change.EffectiveDate).ToList(),
            Overpayments = _overpayments.OrderBy(overpayment => overpayment.Date).ToList()
        };
    }

    private void Validate()
    {
        if (_totalInstallments <= 0)
        {
            throw new InvalidOperationException("Total installments must be greater than zero.");
        }
        if (_installmentDay is < 1 or > 28)
        {
            throw new InvalidOperationException("Installment day must be between 1 and 28.");
        }
        if (_gracePeriodMonths < 0 || _gracePeriodMonths >= _totalInstallments)
        {
            throw new InvalidOperationException("Grace period months must be between 0 and total installments - 1.");
        }
        if (_interestRateChanges.Count == 0)
        {
            throw new InvalidOperationException("At least one interest rate change is required.");
        }
    }
}
