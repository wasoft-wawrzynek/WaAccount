using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Domain;
using WaAccount.Mortgage.Mappers;

namespace WaAccount.Mortgage.Services;

public interface IScheduleRebuildService
{
    Task RebuildAsync(int mortgageId, string userId, CancellationToken cancellationToken = default);
}

public class ScheduleRebuildService(IMortgageRepository mortgageRepository, IScheduleRepository scheduleRepository) : IScheduleRebuildService
{
    private readonly ScheduleGenerator scheduleGenerator = new();

    public async Task RebuildAsync(int mortgageId, string userId, CancellationToken cancellationToken = default)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(mortgageId, userId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {mortgageId} not found.");

        var entries = BuildScheduleEntries(mortgage);

        await scheduleRepository.ReplaceCurrentVersionEntriesAsync(mortgageId, entries, cancellationToken);
    }

    private List<ScheduleEntry> BuildScheduleEntries(Database.Models.Mortgage mortgage)
    {
        var context = ScheduleContextBuilder
            .FromDatabase(mortgage)
            .Build();

        if (context.Disbursements.Count == 0 || context.InterestRateChanges.Count == 0)
            return [];

        var generatedEntries = scheduleGenerator.Generate(context)
            .OrderBy(entry => entry.InstallmentNumber)
            .ToList();

        return generatedEntries
            .Select(entry => entry.ToDb(mortgage.Id, mortgage.BankMargin))
            .ToList();
    }
}
