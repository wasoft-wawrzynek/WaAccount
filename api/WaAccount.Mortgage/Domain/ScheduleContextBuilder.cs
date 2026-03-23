using DbModels = WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Domain;

public static class ScheduleContextBuilder
{
    public static IManualScheduleContextBuilder Manually() => new ManualScheduleContextBuilder();

    public static IScheduleContextBuilder FromDatabase(DbModels.Mortgage mortgage)
    {
        ArgumentNullException.ThrowIfNull(mortgage);

        return new DatabaseScheduleContextBuilder().FromMortgage(mortgage);
    }
}
