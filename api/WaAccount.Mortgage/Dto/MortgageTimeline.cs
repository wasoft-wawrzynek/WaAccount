using System.Text.Json.Serialization;

namespace WaAccount.Mortgage.Dto;

public class MortgageTimeline
{
    public int MortgageId { get; set; }
    public string Name { get; set; } = null!;
    public int TotalInstallments { get; set; }
    public List<MortgageTimelineEvent> Events { get; set; } = [];
    public List<Disbursement> PendingDisbursements { get; set; } = [];
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(InstallmentTimelineEvent), "installment")]
[JsonDerivedType(typeof(OverpaymentTimelineEvent), "overpayment")]
[JsonDerivedType(typeof(DisbursementTimelineEvent), "disbursement")]
[JsonDerivedType(typeof(RateChangeTimelineEvent), "rateChange")]
public abstract class MortgageTimelineEvent
{
    public DateTime Date { get; set; }
}

public class InstallmentTimelineEvent : MortgageTimelineEvent
{
    public int InstallmentNumber { get; set; }
    public decimal BalanceBefore { get; set; }
    public decimal InstallmentAmount { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal PrincipalAmount { get; set; }
    public decimal TotalRate { get; set; }
    public bool IsGracePeriod { get; set; }
}

public class OverpaymentTimelineEvent : MortgageTimelineEvent
{
    public decimal Amount { get; set; }
    public decimal AccruedInterest { get; set; }
    public decimal PrincipalReduction { get; set; }
}

public class DisbursementTimelineEvent : MortgageTimelineEvent
{
    public decimal Amount { get; set; }
}

public class RateChangeTimelineEvent : MortgageTimelineEvent
{
    public decimal? NewWiborRate { get; set; }
    public decimal? BankMargin { get; set; }
    public decimal? NewTotalRate { get; set; }
}