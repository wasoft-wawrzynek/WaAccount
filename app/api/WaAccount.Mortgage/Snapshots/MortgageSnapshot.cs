using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Extensions;

namespace WaAccount.Mortgage.Snapshots;

public class MortgageSnapshot
{
    public int MortgageId { get; init; }
    public string UserId { get; init; } = null!;
    public string Name { get; init; } = null!;
    public int TotalInstallments { get; init; }
    public int GracePeriodMonths { get; init; }
    public WiborFrequency WiborFrequency { get; init; }
    public decimal BankMargin { get; init; }
    public int InstallmentDay { get; init; }

    public List<DisbursementSnapshot> Disbursements { get; } = [];
    public List<InterestRateChangeSnapshot> InterestRateChanges { get; } = [];
    public List<OverpaymentSnapshot> Overpayments { get; } = [];

    public void AddOverpayment(decimal amount, DateTime paymentDate)
    {
        EnsurePositiveAmount(amount);

        var normalizedPaymentDate = Normalize(paymentDate);
        EnsureUniqueOverpaymentDate(normalizedPaymentDate);

        Overpayments.Add(new OverpaymentSnapshot
        {
            Amount = amount,
            PaymentDate = normalizedPaymentDate,
            CreatedAt = DateTime.UtcNow
        });
    }

    public void UpdateOverpayment(int overpaymentId, decimal amount, DateTime paymentDate)
    {
        EnsurePositiveAmount(amount);

        var overpayment = Overpayments.FirstOrDefault(item => item.Id == overpaymentId)
            ?? throw new InvalidOperationException($"Overpayment {overpaymentId} not found for mortgage {MortgageId}.");

        var normalizedPaymentDate = Normalize(paymentDate);
        EnsureUniqueOverpaymentDate(normalizedPaymentDate, overpaymentId);

        overpayment.Amount = amount;
        overpayment.PaymentDate = normalizedPaymentDate;
    }

    public void DeleteOverpayment(int overpaymentId)
    {
        var overpayment = Overpayments.FirstOrDefault(item => item.Id == overpaymentId)
            ?? throw new InvalidOperationException($"Overpayment {overpaymentId} not found for mortgage {MortgageId}.");

        Overpayments.Remove(overpayment);
    }

    public void SetDisbursementDate(int disbursementId, DateTime? disbursementDate)
    {
        var tranche = Disbursements.FirstOrDefault(item => item.Id == disbursementId)
            ?? throw new InvalidOperationException($"Disbursement {disbursementId} not found for mortgage {MortgageId}.");

        tranche.DisbursementDate = disbursementDate.HasValue
            ? Normalize(disbursementDate.Value)
            : null;
    }

    public void ReplaceInterestRates(DateTime? firstRateDate, IReadOnlyList<decimal> rates)
    {
        if (rates.Count == 0)
        {
            InterestRateChanges.Clear();
            return;
        }

        var normalizedFirstRateDate = firstRateDate.HasValue
            ? Normalize(firstRateDate.Value)
            : InterestRateChanges
                .OrderBy(change => change.EffectiveDate)
                .FirstOrDefault()?.EffectiveDate
                ?? throw new InvalidOperationException("First rate date is required when no rates have been set yet.");

        var wiborFrequencyMonths = (int)WiborFrequency;

        InterestRateChanges.Clear();
        for (var index = 0; index < rates.Count; index++)
        {
            InterestRateChanges.Add(new InterestRateChangeSnapshot
            {
                NewWiborRate = rates[index],
                EffectiveDate = normalizedFirstRateDate.AddMonths(index * wiborFrequencyMonths).Normalize(),
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    private static void EnsurePositiveAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Overpayment amount must be positive.");
        }
    }

    private void EnsureUniqueOverpaymentDate(DateTime paymentDate, int? ignoredOverpaymentId = null)
    {
        var hasDuplicate = Overpayments.Any(overpayment =>
            overpayment.PaymentDate == paymentDate &&
            overpayment.Id != ignoredOverpaymentId);

        if (hasDuplicate)
        {
            throw new InvalidOperationException($"An overpayment for {paymentDate:yyyy-MM-dd} already exists for mortgage {MortgageId}.");
        }
    }

    private static DateTime Normalize(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc).Normalize();
}