namespace WaAccount.Common.Functions;

public class ScheduledFunctionsOptions
{
    /// <summary>
    /// If true, includes scheduled (TimerTrigger) functions; if false, excludes them.
    /// Used for API runners that should not expose scheduled functions.
    /// </summary>
    public bool UseScheduled { get; set; } = true;

    /// <summary>
    /// If true, includes HTTP-triggered functions in the function metadata; if false, excludes them.
    /// Used for scheduled runners that should only execute scheduled functions.
    /// </summary>
    public bool UseHttp { get; set; } = true;
}
