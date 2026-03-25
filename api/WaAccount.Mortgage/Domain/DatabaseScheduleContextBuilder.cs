using WaAccount.Mortgage.Domain.Models;
using WaAccount.Mortgage.Mappers;
using DbModels = WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Domain;

internal sealed class DatabaseScheduleContextBuilder : IScheduleContextBuilder
{
    private decimal _bankMargin;
    private int _totalInstallments;
    private int _gracePeriodMonths;
    private int _installmentDay;

    private List<Disbursement> _disbursements = [];
    private List<InterestRateChange> _interestRateChanges = [];
    private List<Overpayment> _overpayments = [];

    public DatabaseScheduleContextBuilder FromMortgage(DbModels.Mortgage mortgage)
    {
        _bankMargin = mortgage.BankMargin;
        _totalInstallments = mortgage.TotalInstallments;
        _gracePeriodMonths = mortgage.GracePeriodMonths;
        _installmentDay = mortgage.InstallmentDay;

        WithTranches(mortgage.Disbursements);
        WithInterestRateChanges(mortgage.InterestRateChanges);
        WithOverpayments(mortgage.Overpayments);

        return this;
    }

    private void WithTranches(IEnumerable<DbModels.Disbursement> tranches)
    {
        _disbursements = tranches
            .Where(tranche => tranche.DisbursementDate.HasValue)
            .Select(tranche => tranche.ToDomain())
            .OrderBy(disbursement => disbursement.Date)
            .ToList();
    }

    private void WithInterestRateChanges(IEnumerable<DbModels.InterestRateChange> changes)
    {
        _interestRateChanges = changes
            .OrderBy(change => change.EffectiveDate)
            .ThenBy(change => change.Id)
            .Select(change => change.ToDomain(_bankMargin))
            .ToList();
    }

    private void WithOverpayments(IEnumerable<DbModels.Overpayment> overpayments)
    {
        _overpayments = overpayments
            .OrderBy(overpayment => overpayment.PaymentDate)
            .ThenBy(overpayment => overpayment.Id)
            .Select(overpayment => overpayment.ToDomain())
            .ToList();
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
