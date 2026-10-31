namespace WaAccount.Invoices.Dto;

public class TimeLogReadinessDetails
{
    public required int BusinessDaysTotal { get; set; }

    public required int BusinessDaysCompleted { get; set; }

    public required List<string> MissingDates { get; set; }
}