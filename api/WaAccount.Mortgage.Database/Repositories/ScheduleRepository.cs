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

    /// <summary>
    /// Deletes a schedule version and all its entries.
    /// </summary>
    Task<bool> DeleteVersionAsync(int versionId, CancellationToken cancellationToken = default);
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
            .ThenByDescending(sv => sv.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<ScheduleVersion>> GetAllVersionsAsync(int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.ScheduleVersions
            .AsNoTracking()
            .Include(sv => sv.Entries)
            .Where(sv => sv.MortgageId == mortgageId)
            .OrderBy(sv => sv.CreatedAt)
            .ThenBy(sv => sv.Id)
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

    public async Task<bool> DeleteVersionAsync(int versionId, CancellationToken cancellationToken = default)
    {
        var version = await dbContext.ScheduleVersions
            .Include(item => item.Entries)
            .FirstOrDefaultAsync(item => item.Id == versionId, cancellationToken);

        if (version is null)
        {
            return false;
        }

        if (version.Entries.Count > 0)
        {
            dbContext.ScheduleEntries.RemoveRange(version.Entries);
        }

        dbContext.ScheduleVersions.Remove(version);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
