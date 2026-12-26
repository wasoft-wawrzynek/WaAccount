using WaAccount.Mortgage.Domain.Models;
using WaAccount.Mortgage.Mappers;
using DbModels = WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Domain;

public interface IDatabaseScheduleContextBuilder : IScheduleContextBuilder
{
    /// <summary>
    /// Initializes the builder with all data from the specified mortgage entity.
    /// </summary>
    IDatabaseScheduleContextBuilder FromMortgage(DbModels.Mortgage mortgage);

    /// <summary>
    /// Overrides the disbursements to use when building the schedule context.
    /// </summary>
    IDatabaseScheduleContextBuilder WithDisbursements(IEnumerable<DbModels.Disbursement> disbursements);

    /// <summary>
    /// Overrides the overpayments to use when building the schedule context.
    /// </summary>
    IDatabaseScheduleContextBuilder WithOverpayments(IEnumerable<DbModels.Overpayment> overpayments);

    /// <summary>
    /// Overrides the interest rate changes to use when building the schedule context.
    /// </summary>
    public IDatabaseScheduleContextBuilder WithInterestRateChanges(IEnumerable<DbModels.InterestRateChange> changes);
}

internal sealed class DatabaseScheduleContextBuilder : IDatabaseScheduleContextBuilder
{
    private decimal _bankMargin;
    private int _totalInstallments;
    private int _gracePeriodMonths;
    private int _installmentDay;

    private List<Disbursement> _disbursements = [];
    private List<InterestRateChange> _interestRateChanges = [];
    private List<Overpayment> _overpayments = [];

    public IDatabaseScheduleContextBuilder FromMortgage(DbModels.Mortgage mortgage)
    {
        _bankMargin = mortgage.BankMargin;
        _totalInstallments = mortgage.TotalInstallments;
        _gracePeriodMonths = mortgage.GracePeriodMonths;
        _installmentDay = mortgage.InstallmentDay;

        WithDisbursements(mortgage.Disbursements);
        WithInterestRateChanges(mortgage.InterestRateChanges);
        WithOverpayments(mortgage.Overpayments);

        return this;
    }

    public IDatabaseScheduleContextBuilder WithDisbursements(IEnumerable<DbModels.Disbursement> disbursements)
    {
        _disbursements = disbursements
            .Where(tranche => tranche.DisbursementDate.HasValue)
            .Select(tranche => tranche.ToDomain())
            .OrderBy(disbursement => disbursement.Date)
            .ToList();

        return this;
    }

    public IDatabaseScheduleContextBuilder WithInterestRateChanges(IEnumerable<DbModels.InterestRateChange> changes)
    {
        _interestRateChanges = changes
            .OrderBy(change => change.EffectiveDate)
            .ThenBy(change => change.Id)
            .Select(change => change.ToDomain(_bankMargin))
            .ToList();

            return this;
    }

    public IDatabaseScheduleContextBuilder WithOverpayments(IEnumerable<DbModels.Overpayment> overpayments)
    {
        _overpayments = overpayments
            .OrderBy(overpayment => overpayment.PaymentDate)
            .ThenBy(overpayment => overpayment.Id)
            .Select(overpayment => overpayment.ToDomain())
            .ToList();

        return this;
    }

    public ScheduleContext Build() => new()
    {
        TotalInstallments = _totalInstallments,
        GracePeriodMonths = _gracePeriodMonths,
        InstallmentDay = _installmentDay,
        Disbursements = _disbursements,
        InterestRateChanges = _interestRateChanges,
        Overpayments = _overpayments
    };
}
