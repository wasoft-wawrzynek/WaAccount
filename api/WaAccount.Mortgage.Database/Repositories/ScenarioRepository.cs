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

    /// <summary>
    /// Returns all alternative (non-main) scenarios for a mortgage, including linked disbursements and overpayments.
    /// </summary>
    Task<List<Scenario>> GetAlternativeScenariosAsync(int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single alternative scenario with its linked disbursements and overpayments.
    /// </summary>
    Task<Scenario?> GetAlternativeScenarioWithDetailsAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new alternative scenario for a mortgage.
    /// </summary>
    Task<Scenario> CreateAlternativeScenarioAsync(int mortgageId, string name, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates name and linked items of an existing alternative scenario.
    /// </summary>
    Task UpdateAlternativeScenarioAsync(int scenarioId, int mortgageId, string name, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an alternative scenario.
    /// </summary>
    Task DeleteAlternativeScenarioAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default);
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
        var scenarios = await dbContext.Scenarios
            .Include(s => s.Entries)
            .Where(s => s.MortgageId == mortgageId && s.IsMain)
            .ToListAsync(cancellationToken);

        Scenario currentScenario;

        if (scenarios.Count == 0)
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
        else
        {
            currentScenario = scenarios[^1];
            var legacyScenarios = scenarios.Take(scenarios.Count - 1).ToList();

            foreach (var legacyScenario in legacyScenarios)
            {
                if (legacyScenario.Entries.Count > 0)
                {
                    dbContext.Installments.RemoveRange(legacyScenario.Entries);
                }
            }

            if (legacyScenarios.Count > 0)
            {
                dbContext.Scenarios.RemoveRange(legacyScenarios);
            }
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

    public async Task<Scenario?> GetAlternativeScenarioWithDetailsAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Scenarios
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Disbursements)
            .Include(s => s.Overpayments)
            .Where(s => s.Id == scenarioId && s.MortgageId == mortgageId && !s.IsMain)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Scenario> CreateAlternativeScenarioAsync(int mortgageId, string name, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, CancellationToken cancellationToken = default)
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
            IsMain = false,
            CreatedAt = DateTime.UtcNow,
            Disbursements = disbursements,
            Overpayments = overpayments
        };

        dbContext.Scenarios.Add(scenario);
        await dbContext.SaveChangesAsync(cancellationToken);
        return scenario;
    }

    public async Task UpdateAlternativeScenarioAsync(int scenarioId, int mortgageId, string name, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, CancellationToken cancellationToken = default)
    {
        var disbursementIdList = disbursementIds.ToList();
        var overpaymentIdList = overpaymentIds.ToList();

        var scenario = await dbContext.Scenarios
            .AsSplitQuery()
            .Include(s => s.Disbursements)
            .Include(s => s.Overpayments)
            .Where(s => s.Id == scenarioId && s.MortgageId == mortgageId && !s.IsMain)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"Alternative scenario {scenarioId} not found for mortgage {mortgageId}.");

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

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAlternativeScenarioAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default)
    {
        var scenario = await dbContext.Scenarios
            .Include(s => s.Entries)
            .Where(s => s.Id == scenarioId && s.MortgageId == mortgageId && !s.IsMain)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"Alternative scenario {scenarioId} not found for mortgage {mortgageId}.");

        if (scenario.Entries.Count > 0)
        {
            dbContext.Installments.RemoveRange(scenario.Entries);
        }

        dbContext.Scenarios.Remove(scenario);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
