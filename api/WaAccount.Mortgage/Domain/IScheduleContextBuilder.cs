namespace WaAccount.Mortgage.Domain;

public interface IScheduleContextBuilder
{
    /// <summary>
    /// Builds the schedule context from the configured loan data.
    /// </summary>
    ScheduleContext Build();
}
