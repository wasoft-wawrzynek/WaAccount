using System.Text.Json.Serialization;

namespace WaAccount.Mortgage.Dto;

public class ComparisonTimeline
{
    public int MortgageId { get; set; }
    public string MortgageName { get; set; } = null!;
    public int ScenarioId { get; set; }
    public string ScenarioName { get; set; } = null!;
    public List<ComparisonTimelineEvent> Events { get; set; } = [];
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ComparisonInstallmentEvent), "installment")]
[JsonDerivedType(typeof(ComparisonOverpaymentEvent), "overpayment")]
[JsonDerivedType(typeof(ComparisonDisbursementEvent), "disbursement")]
public abstract class ComparisonTimelineEvent
{
    public DateTime Date { get; set; }
}

public class ComparisonInstallmentEvent : ComparisonTimelineEvent
{
    public int InstallmentNumber { get; set; }

    public decimal MainInstallmentAmount { get; set; }
    public decimal MainTotalPaid { get; set; }
    public decimal MainRemainingPrincipal { get; set; }
    public decimal MainTotalCost { get; set; }

    public decimal ScenarioInstallmentAmount { get; set; }
    public decimal ScenarioTotalPaid { get; set; }
    public decimal ScenarioRemainingPrincipal { get; set; }
    public decimal ScenarioTotalCost { get; set; }

    /// <summary>Positive value means the scenario is more expensive than the main schedule (main is better).</summary>
    public decimal CostDifference { get; set; }
}

public class ComparisonOverpaymentEvent : ComparisonTimelineEvent
{
    public decimal Amount { get; set; }
    public bool IsInMain { get; set; }
    public bool IsInScenario { get; set; }
}

public class ComparisonDisbursementEvent : ComparisonTimelineEvent
{
    public decimal Amount { get; set; }
    public bool IsInMain { get; set; }
    public bool IsInScenario { get; set; }
}
