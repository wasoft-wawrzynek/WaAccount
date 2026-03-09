using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IScheduleRepository
{
    /// <summary>
    /// Returns the latest schedule version with entries for a mortgage.
    /// </summary>
    Task<ScheduleVersion?> GetLatestVersionAsync(int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all schedule versions with entries for a mortgage, ordered from oldest to newest.
    /// </summary>
    Task<List<ScheduleVersion>> GetAllVersionsAsync(int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a new schedule version and its associated entries.
    /// </summary>
    Task<ScheduleVersion> AddVersionAsync(ScheduleVersion version, List<ScheduleEntry> entries, CancellationToken cancellationToken = default);
}

public class ScheduleRepository(MortgageDbContext dbContext) : IScheduleRepository
{
    public async Task<ScheduleVersion?> GetLatestVersionAsync(int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.ScheduleVersions
            .AsNoTracking()
            .Include(sv => sv.Entries)
            .Where(sv => sv.MortgageId == mortgageId)
            .OrderByDescending(sv => sv.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<ScheduleVersion>> GetAllVersionsAsync(int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.ScheduleVersions
            .AsNoTracking()
            .Include(sv => sv.Entries)
            .Where(sv => sv.MortgageId == mortgageId)
            .OrderBy(sv => sv.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<ScheduleVersion> AddVersionAsync(ScheduleVersion version, List<ScheduleEntry> entries, CancellationToken cancellationToken = default)
    {
        version.Entries = new List<ScheduleEntry>();
        dbContext.ScheduleVersions.Add(version);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var entry in entries)
        {
            entry.ScheduleVersionId = version.Id;
        }

        dbContext.ScheduleEntries.AddRange(entries);
        await dbContext.SaveChangesAsync(cancellationToken);

        version.Entries = entries;
        return version;
    }
}
