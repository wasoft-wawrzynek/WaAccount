namespace WaAccount.Invoices.Domain;

public record TimeLogReadiness(
    double? HourlyRate,
    double? ManagementHours,
    double? CodingHours,
    int BusinessDaysTotal,
    int BusinessDaysCompleted,
    IReadOnlyList<DateOnly> MissingBusinessDates)
{
    public bool AreBusinessDaysCompleted => MissingBusinessDates.Count == 0 && BusinessDaysCompleted == BusinessDaysTotal;

    public bool IsReady => HourlyRate is > 0 && ManagementHours.HasValue && CodingHours.HasValue && AreBusinessDaysCompleted;
}