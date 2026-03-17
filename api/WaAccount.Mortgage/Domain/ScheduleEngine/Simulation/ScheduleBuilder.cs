using WaAccount.Mortgage.Domain.ScheduleEngine.Domain;
using WaAccount.Mortgage.Extensions;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

public class ScheduleBuilder
{
    private DateTime _loanStartDate;
    private int _totalInstallments;
    private int _gracePeriodMonths;
    private int _installmentDay;
    private int _wiborFrequencyMonths;
    private decimal _bankMargin;

    private readonly List<Disbursement> disbursements = [];
    private readonly List<(DateTime Date, decimal WiborRate)> wiborRateChanges = [];
    private readonly List<Overpayment> overpayments = [];

    public ScheduleBuilder WithLoanStartDate(DateTime value)
    {
        _loanStartDate = value.Normalize();
        return this;
    }

    public ScheduleBuilder WithLoanTerms(int installments, int graceMonths, int paymentDay)
    {
        _totalInstallments = installments;
        _gracePeriodMonths = graceMonths;
        _installmentDay = paymentDay;
        return this;
    }

    public ScheduleBuilder WithBankMargin(decimal margin)
    {
        _bankMargin = margin;
        return this;
    }

    public ScheduleBuilder WithWiborFrequencyMonths(int months)
    {
        _wiborFrequencyMonths = months;
        return this;
    }

    public ScheduleBuilder WithInitialWiborRate(decimal wiborRate)
    {
        if (_loanStartDate == default)
        {
            throw new InvalidOperationException("Loan start date must be set before initial WIBOR rate.");
        }

        wiborRateChanges.Add((_loanStartDate, wiborRate));

        return this;
    }

    public ScheduleBuilder AddInterestRateChange(DateTime effectiveDate, decimal wiborRate)
    {
        wiborRateChanges.Add((effectiveDate.Normalize(), wiborRate));

        return this;
    }

    public ScheduleBuilder AddNextInterestRateChange(decimal wiborRate)
    {
        if (_wiborFrequencyMonths <= 0)
        {
            throw new InvalidOperationException("WIBOR frequency must be greater than zero.");
        }

        if (wiborRateChanges.Count == 0)
        {
            throw new InvalidOperationException("Initial WIBOR rate is required before adding sequential changes.");
        }

        var latestEffectiveDate = wiborRateChanges
            .OrderByDescending(change => change.Date)
            .First()
            .Date;

        var nextEffectiveDate = latestEffectiveDate.AddMonths(_wiborFrequencyMonths);
        return AddInterestRateChange(nextEffectiveDate, wiborRate);
    }

    public ScheduleBuilder AddDisbursement(DateTime date, decimal amount)
    {
        disbursements.Add(new Disbursement(date.Normalize(), amount));

        return this;
    }

    public ScheduleBuilder AddOverpayment(DateTime date, decimal amount)
    {
        overpayments.Add(new Overpayment(date.Normalize(), amount));

        return this;
    }

    public ScheduleContext Build()
    {
        Validate();

        var annualInterestRates = wiborRateChanges
            .OrderBy(change => change.Date)
            .Select(change => new InterestRateChange(change.Date, change.WiborRate + _bankMargin))
            .ToList();

        return new ScheduleContext
        {
            TotalInstallments = _totalInstallments,
            GracePeriodMonths = _gracePeriodMonths,
            InstallmentDay = _installmentDay,
            Disbursements = disbursements.OrderBy(disbursement => disbursement.Date).ToList(),
            InterestRateChanges = annualInterestRates,
            Overpayments = overpayments.OrderBy(overpayment => overpayment.Date).ToList()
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
        if (_wiborFrequencyMonths < 0)
        {
            throw new InvalidOperationException("WIBOR frequency cannot be negative.");
        }
        if (_bankMargin < 0)
        {
            throw new InvalidOperationException("Bank margin cannot be negative.");
        }
        if (_gracePeriodMonths < 0 || _gracePeriodMonths >= _totalInstallments)
        {
            throw new InvalidOperationException("Grace period months must be between 0 and total installments - 1.");
        }
    }
}
