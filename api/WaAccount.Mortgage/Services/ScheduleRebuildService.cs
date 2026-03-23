namespace WaAccount.Mortgage.Services;

public interface IScheduleRebuildService
{
    Task RebuildAsync(int mortgageId, string userId, CancellationToken cancellationToken = default);
}

public class ScheduleRebuildService(IMortgageProjectionService mortgageProjectionService) : IScheduleRebuildService
{
    public async Task RebuildAsync(int mortgageId, string userId, CancellationToken cancellationToken = default)
    {
        var snapshot = await mortgageProjectionService.LoadSnapshotAsync(mortgageId, userId, cancellationToken);
        var projection = mortgageProjectionService.Calculate(snapshot);
        await mortgageProjectionService.PersistAsync(snapshot, projection, cancellationToken);
    }
}
