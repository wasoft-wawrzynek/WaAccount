using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IScenarioRepository
{
    /// <summary>
    /// Returns the main scenario with entries for a mortgage.
    /// </summary>
    Task<Scenario?> GetMainScenarioAsync(int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces entries in the main scenario for a mortgage.
    /// Ensures only a single scenario remains for the mortgage.
    /// </summary>
    Task<Scenario> ReplaceMainScenarioScheduleAsync(int mortgageId, List<Installment> entries, CancellationToken cancellationToken = default);
}

public class ScenarioRepository(MortgageDbContext dbContext) : IScenarioRepository
{
    public async Task<Scenario?> GetMainScenarioAsync(int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Scenarios
            .AsNoTracking()
            .Include(s => s.Entries)
            .Where(s => s.MortgageId == mortgageId && s.IsMain)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Scenario> ReplaceMainScenarioScheduleAsync(int mortgageId, List<Installment> entries, CancellationToken cancellationToken = default)
    {
        var currentScenario = await dbContext.Scenarios
            .Include(s => s.Entries)
            .Where(s => s.MortgageId == mortgageId && s.IsMain)
            .FirstOrDefaultAsync(cancellationToken);

        if (currentScenario is null)
        {
            currentScenario = new Scenario
            {
                Name = "Main",
                IsMain = true,
                MortgageId = mortgageId,
                CreatedAt = DateTime.UtcNow
            };

            dbContext.Scenarios.Add(currentScenario);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (currentScenario.Entries.Count > 0)
        {
            dbContext.Installments.RemoveRange(currentScenario.Entries);
        }

        currentScenario.CreatedAt = DateTime.UtcNow;

        foreach (var entry in entries)
        {
            entry.MortgageId = mortgageId;
            entry.ScenarioId = currentScenario.Id;
        }

        if (entries.Count > 0)
        {
            dbContext.Installments.AddRange(entries);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        currentScenario.Entries = entries;
        return currentScenario;
    }
}
