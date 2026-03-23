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
    /// Replaces entries in the current schedule version for a mortgage.
    /// Ensures only a single version remains for the mortgage.
    /// </summary>
    Task<ScheduleVersion> ReplaceCurrentVersionEntriesAsync(int mortgageId, List<ScheduleEntry> entries, CancellationToken cancellationToken = default);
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

    public async Task<ScheduleVersion> ReplaceCurrentVersionEntriesAsync(int mortgageId, List<ScheduleEntry> entries, CancellationToken cancellationToken = default)
    {
        var versions = await dbContext.ScheduleVersions
            .Include(sv => sv.Entries)
            .Where(sv => sv.MortgageId == mortgageId)
            .OrderBy(sv => sv.CreatedAt)
            .ThenBy(sv => sv.Id)
            .ToListAsync(cancellationToken);

        ScheduleVersion currentVersion;

        if (versions.Count == 0)
        {
            currentVersion = new ScheduleVersion
            {
                MortgageId = mortgageId,
                CreatedAt = DateTime.UtcNow
            };

            dbContext.ScheduleVersions.Add(currentVersion);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            currentVersion = versions[^1];
            var legacyVersions = versions.Take(versions.Count - 1).ToList();

            foreach (var legacyVersion in legacyVersions)
            {
                if (legacyVersion.Entries.Count > 0)
                {
                    dbContext.ScheduleEntries.RemoveRange(legacyVersion.Entries);
                }
            }

            if (legacyVersions.Count > 0)
            {
                dbContext.ScheduleVersions.RemoveRange(legacyVersions);
            }
        }

        if (currentVersion.Entries.Count > 0)
        {
            dbContext.ScheduleEntries.RemoveRange(currentVersion.Entries);
        }

        currentVersion.CreatedAt = DateTime.UtcNow;

        foreach (var entry in entries)
        {
            entry.MortgageId = mortgageId;
            entry.ScheduleVersionId = currentVersion.Id;
        }

        if (entries.Count > 0)
        {
            dbContext.ScheduleEntries.AddRange(entries);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        currentVersion.Entries = entries;
        return currentVersion;
    }
}
