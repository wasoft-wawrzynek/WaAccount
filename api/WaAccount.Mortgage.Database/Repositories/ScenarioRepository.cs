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
    /// </summary>
    Task<Scenario?> GetWithDetailsAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new scenario for a mortgage with its linked disbursements, overpayments, and installments.
    /// </summary>
    Task<Scenario> CreateAsync(int mortgageId, string name, bool isMain, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, List<Installment> entries, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the name, linked disbursements, linked overpayments, and installments of an existing scenario.
    /// </summary>
    Task UpdateAsync(int scenarioId, int mortgageId, string name, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, List<Installment> entries, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a scenario and its installments.
    /// </summary>
    Task DeleteAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the installments of the main scenario for a mortgage.
    /// Creates the main scenario record if it does not yet exist.
    /// </summary>
    Task ReplaceMainScheduleAsync(int mortgageId, List<Installment> entries, CancellationToken cancellationToken = default);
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

    public async Task ReplaceMainScheduleAsync(int mortgageId, List<Installment> entries, CancellationToken cancellationToken = default)
    {
        var scenario = await dbContext.Scenarios
            .Include(s => s.Entries)
            .Where(s => s.MortgageId == mortgageId && s.IsMain)
            .SingleOrDefaultAsync(cancellationToken);

        if (scenario is null)
        {
            scenario = new Scenario
            {
                Name = "Main",
                IsMain = true,
                MortgageId = mortgageId,
                CreatedAt = DateTime.UtcNow
            };

            dbContext.Scenarios.Add(scenario);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else if (scenario.Entries.Count > 0)
        {
            dbContext.Installments.RemoveRange(scenario.Entries);
        }

        scenario.CreatedAt = DateTime.UtcNow;

        foreach (var entry in entries)
        {
            entry.MortgageId = mortgageId;
            entry.ScenarioId = scenario.Id;
        }

        dbContext.Installments.AddRange(entries);
        await dbContext.SaveChangesAsync(cancellationToken);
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

        var scenario = new Scenario
        {
            MortgageId = mortgageId,
            Name = name,
            IsMain = isMain,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Scenarios.Add(scenario);
        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.ScenarioDisbursements.AddRange(
            disbursementIdList.Select(id => new ScenarioDisbursement { ScenarioId = scenario.Id, DisbursementId = id }));

        dbContext.ScenarioOverpayments.AddRange(
            overpaymentIdList.Select(id => new ScenarioOverpayment { ScenarioId = scenario.Id, OverpaymentId = id }));

        foreach (var entry in entries)
        {
            entry.MortgageId = mortgageId;
            entry.ScenarioId = scenario.Id;
        }

        dbContext.Installments.AddRange(entries);
        await dbContext.SaveChangesAsync(cancellationToken);

        return scenario;
    }

    public async Task UpdateAsync(int scenarioId, int mortgageId, string name, IEnumerable<int> disbursementIds, IEnumerable<int> overpaymentIds, List<Installment> entries, CancellationToken cancellationToken = default)
    {
        var disbursementIdList = disbursementIds.ToList();
        var overpaymentIdList = overpaymentIds.ToList();

        var scenario = await dbContext.Scenarios
            .Include(s => s.Entries)
            .Where(s => s.Id == scenarioId && s.MortgageId == mortgageId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"Scenario {scenarioId} not found for mortgage {mortgageId}.");

        scenario.Name = name;

        var existingDisbursements = await dbContext.ScenarioDisbursements
            .Where(sd => sd.ScenarioId == scenarioId)
            .ToListAsync(cancellationToken);
        dbContext.ScenarioDisbursements.RemoveRange(existingDisbursements);

        var existingOverpayments = await dbContext.ScenarioOverpayments
            .Where(so => so.ScenarioId == scenarioId)
            .ToListAsync(cancellationToken);
        dbContext.ScenarioOverpayments.RemoveRange(existingOverpayments);

        dbContext.ScenarioDisbursements.AddRange(
            disbursementIdList.Select(id => new ScenarioDisbursement { ScenarioId = scenarioId, DisbursementId = id }));

        dbContext.ScenarioOverpayments.AddRange(
            overpaymentIdList.Select(id => new ScenarioOverpayment { ScenarioId = scenarioId, OverpaymentId = id }));

        if (scenario.Entries.Count > 0)
        {
            dbContext.Installments.RemoveRange(scenario.Entries);
        }

        foreach (var entry in entries)
        {
            entry.MortgageId = mortgageId;
            entry.ScenarioId = scenarioId;
        }

        dbContext.Installments.AddRange(entries);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default)
    {
        var scenario = await dbContext.Scenarios
            .Include(s => s.Entries)
            .Where(s => s.Id == scenarioId && s.MortgageId == mortgageId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"Scenario {scenarioId} not found for mortgage {mortgageId}.");

        if (scenario.Entries.Count > 0)
        {
            dbContext.Installments.RemoveRange(scenario.Entries);
        }

        dbContext.Scenarios.Remove(scenario);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
