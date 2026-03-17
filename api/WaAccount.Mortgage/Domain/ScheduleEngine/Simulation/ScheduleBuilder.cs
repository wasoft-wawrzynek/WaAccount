using WaAccount.Mortgage.Domain.ScheduleEngine.Domain;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

public class ScheduleBuilder
{
    private DateTime loanStartDate;
    private int totalInstallments;
    private int gracePeriodMonths;
    private int installmentDay;
    private int wiborFrequencyMonths;
    private decimal bankMargin;

    private readonly List<ScheduleDisbursement> disbursements = [];
    private readonly List<ScheduleInterestRateChange> interestRateChanges = [];
    private readonly List<ScheduleOverpayment> overpayments = [];

    public ScheduleBuilder WithLoanStartDate(DateTime value)
    {
        loanStartDate = ScheduleContext.NormalizeUtcDate(value);
        return this;
    }

    public ScheduleBuilder WithLoanTerms(int installments, int graceMonths, int paymentDay)
    {
        totalInstallments = installments;
        gracePeriodMonths = graceMonths;
        installmentDay = paymentDay;
        return this;
    }

    public ScheduleBuilder WithBankMargin(decimal margin)
    {
        bankMargin = margin;
        return this;
    }

    public ScheduleBuilder WithWiborFrequencyMonths(int months)
    {
        wiborFrequencyMonths = months;
        return this;
    }

    public ScheduleBuilder WithInitialWiborRate(decimal wiborRate)
    {
        if (loanStartDate == default)
        {
            throw new InvalidOperationException("Loan start date must be set before initial WIBOR rate.");
        }

        interestRateChanges.Add(new ScheduleInterestRateChange
        {
            EffectiveDate = loanStartDate,
            NewWiborRate = wiborRate
        });

        return this;
    }

    public ScheduleBuilder AddInterestRateChange(DateTime effectiveDate, decimal wiborRate)
    {
        interestRateChanges.Add(new ScheduleInterestRateChange
        {
            EffectiveDate = ScheduleContext.NormalizeUtcDate(effectiveDate),
            NewWiborRate = wiborRate
        });

        return this;
    }

    public ScheduleBuilder AddNextInterestRateChange(decimal wiborRate)
    {
        if (wiborFrequencyMonths <= 0)
        {
            throw new InvalidOperationException("WIBOR frequency must be greater than zero.");
        }

        if (interestRateChanges.Count == 0)
        {
            throw new InvalidOperationException("Initial WIBOR rate is required before adding sequential changes.");
        }

        var latestEffectiveDate = interestRateChanges
            .OrderByDescending(change => change.EffectiveDate)
            .First()
            .EffectiveDate;

        var nextEffectiveDate = latestEffectiveDate.AddMonths(wiborFrequencyMonths);
        return AddInterestRateChange(nextEffectiveDate, wiborRate);
    }

    public ScheduleBuilder AddDisbursement(DateTime date, decimal amount)
    {
        disbursements.Add(new ScheduleDisbursement
        {
            Date = ScheduleContext.NormalizeUtcDate(date),
            Amount = amount
        });

        return this;
    }

    public ScheduleBuilder AddOverpayment(DateTime date, decimal amount)
    {
        overpayments.Add(new ScheduleOverpayment
        {
            Date = ScheduleContext.NormalizeUtcDate(date),
            Amount = amount
        });

        return this;
    }

    public ScheduleContext Build()
    {
        if (totalInstallments <= 0)
        {
            throw new InvalidOperationException("Total installments must be greater than zero.");
        }

        if (installmentDay is < 1 or > 31)
        {
            throw new InvalidOperationException("Installment day must be between 1 and 31.");
        }

        if (interestRateChanges.Count == 0)
        {
            throw new InvalidOperationException("At least one WIBOR rate change is required.");
        }

        return new ScheduleContext
        {
            LoanStartDate = loanStartDate,
            TotalInstallments = totalInstallments,
            GracePeriodMonths = gracePeriodMonths,
            InstallmentDay = installmentDay,
            WiborFrequencyMonths = wiborFrequencyMonths,
            BankMargin = bankMargin,
            Disbursements = disbursements.OrderBy(disbursement => disbursement.Date).ToList(),
            InterestRateChanges = interestRateChanges.OrderBy(change => change.EffectiveDate).ToList(),
            Overpayments = overpayments.OrderBy(overpayment => overpayment.Date).ToList()
        };
    }
}
