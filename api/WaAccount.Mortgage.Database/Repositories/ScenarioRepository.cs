using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IScenarioRepository
{
    /// <summary>
    /// Returns the main scenario for a mortgage.
    /// </summary>
    Task<Scenario?> GetMainScenarioAsync(int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns alternative scenarios for a mortgage.
    /// </summary>
    Task<List<Scenario>> GetAlternativeScenariosAsync(int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single scenario with linked disbursements, overpayments and entries.
    /// Can be optionally constrained by IsMain.
    /// </summary>
    Task<Scenario?> GetWithDetailsAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new scenario for a mortgage with its linked items and installments.
    /// </summary>
    Task<Scenario> CreateAsync(int mortgageId, string name, bool isMain, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, List<Installment> entries, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates name, linked items, and installments of an existing scenario.
    /// Can be optionally constrained by IsMain.
    /// </summary>
    Task UpdateAsync(int scenarioId, int mortgageId, string name, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, List<Installment> entries, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a scenario.
    /// Can be optionally constrained by IsMain.
    /// </summary>
    Task DeleteAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces entries for a scenario identified by mortgage and IsMain.
    /// If not found, a new scenario is created.
    /// </summary>
    Task<Scenario> ReplaceScheduleAsync(int mortgageId, bool isMain, string name, List<Installment> entries, CancellationToken cancellationToken = default);
}

public class ScenarioRepository(MortgageDbContext dbContext) : IScenarioRepository
{
    public async Task<List<Scenario>> GetAlternativeScenariosAsync(int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Scenarios
            .AsNoTracking()
            .Include(s => s.Disbursements)
            .Include(s => s.Overpayments)
            .Where(s => s.MortgageId == mortgageId && !s.IsMain)
            .OrderBy(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Scenario?> GetMainScenarioAsync(int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Scenarios
            .AsNoTracking()
            .Include(s => s.Entries)
            .Where(s => s.MortgageId == mortgageId && s.IsMain)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Scenario> ReplaceScheduleAsync(int mortgageId, bool isMain, string name, List<Installment> entries, CancellationToken cancellationToken = default)
    {
        var currentScenario = await dbContext.Scenarios
            .Include(s => s.Entries)
            .Where(s => s.MortgageId == mortgageId && s.IsMain == isMain)
            .SingleOrDefaultAsync(cancellationToken);

        if (currentScenario is null)
        {
            currentScenario = new Scenario
            {
                Name = name,
                IsMain = isMain,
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
        currentScenario.Name = name;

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

    public async Task<Scenario?> GetWithDetailsAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Scenarios
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Disbursements)
            .Include(s => s.Overpayments)
            .Include(s => s.Entries)
            .Where(s => s.Id == scenarioId && s.MortgageId == mortgageId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Scenario> CreateAsync(int mortgageId, string name, bool isMain, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, List<Installment> entries, CancellationToken cancellationToken = default)
    {
        var disbursementIdList = disbursementIds.ToList();
        var overpaymentIdList = overpaymentIds.ToList();

        var disbursements = await dbContext.Disbursements
            .Where(d => d.MortgageId == mortgageId && disbursementIdList.Contains(d.Id))
            .ToListAsync(cancellationToken);

        var overpayments = await dbContext.Overpayments
            .Where(o => o.MortgageId == mortgageId && overpaymentIdList.Contains(o.Id))
            .ToListAsync(cancellationToken);

        var scenario = new Scenario
        {
            MortgageId = mortgageId,
            Name = name,
            IsMain = isMain,
            CreatedAt = DateTime.UtcNow,
            Disbursements = disbursements,
            Overpayments = overpayments,
            Entries = entries
        };

        dbContext.Scenarios.Add(scenario);
        await dbContext.SaveChangesAsync(cancellationToken);
        return scenario;
    }

    public async Task UpdateAsync(int scenarioId, int mortgageId, string name, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, List<Installment> entries, CancellationToken cancellationToken = default)
    {
        var disbursementIdList = disbursementIds.ToList();
        var overpaymentIdList = overpaymentIds.ToList();

        var scenarioQuery = dbContext.Scenarios
            .AsSplitQuery()
            .Include(s => s.Disbursements)
            .Include(s => s.Overpayments)
            .Include(s => s.Entries)
            .Where(s => s.Id == scenarioId && s.MortgageId == mortgageId);

        var scenario = await scenarioQuery.FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"Scenario {scenarioId} not found for mortgage {mortgageId}.");

        scenario.Name = name;

        var newDisbursements = await dbContext.Disbursements
            .Where(d => d.MortgageId == mortgageId && disbursementIdList.Contains(d.Id))
            .ToListAsync(cancellationToken);

        var newOverpayments = await dbContext.Overpayments
            .Where(o => o.MortgageId == mortgageId && overpaymentIdList.Contains(o.Id))
            .ToListAsync(cancellationToken);

        scenario.Disbursements.Clear();
        foreach (var d in newDisbursements)
        {
            scenario.Disbursements.Add(d);
        }

        scenario.Overpayments.Clear();
        foreach (var o in newOverpayments)
        {
            scenario.Overpayments.Add(o);
        }

        // Replace entries
        scenario.Entries.Clear();
        foreach (var entry in entries)
        {
            scenario.Entries.Add(entry);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default)
    {
        var scenarioQuery = dbContext.Scenarios
            .Include(s => s.Entries)
            .Where(s => s.Id == scenarioId && s.MortgageId == mortgageId);

        var scenario = await scenarioQuery.FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"Scenario {scenarioId} not found for mortgage {mortgageId}.");

        if (scenario.Entries.Count > 0)
        {
            dbContext.Installments.RemoveRange(scenario.Entries);
        }

        dbContext.Scenarios.Remove(scenario);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
