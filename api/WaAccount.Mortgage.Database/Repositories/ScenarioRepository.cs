using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IScenarioRepository
{
    /// <summary>
    /// Returns all scenarios for a given mortgage.
    /// </summary>
    Task<List<MortgageScenario>> GetByMortgageIdAsync(int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single scenario by id for a given mortgage.
    /// </summary>
    Task<MortgageScenario?> GetByIdAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new scenario and returns it with the generated id.
    /// </summary>
    Task<MortgageScenario> AddAsync(MortgageScenario scenario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves changes to an existing scenario.
    /// </summary>
    Task UpdateAsync(MortgageScenario scenario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a scenario by id.
    /// </summary>
    Task DeleteAsync(MortgageScenario scenario, CancellationToken cancellationToken = default);
}

public class ScenarioRepository(MortgageDbContext dbContext) : IScenarioRepository
{
    public async Task<List<MortgageScenario>> GetByMortgageIdAsync(int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.MortgageScenarios
            .AsNoTracking()
            .Include(s => s.Disbursements)
            .Include(s => s.Overpayments)
            .Where(s => s.MortgageId == mortgageId)
            .OrderBy(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<MortgageScenario?> GetByIdAsync(int scenarioId, int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.MortgageScenarios
            .AsNoTracking()
            .Include(s => s.Disbursements)
            .Include(s => s.Overpayments)
            .FirstOrDefaultAsync(s => s.Id == scenarioId && s.MortgageId == mortgageId, cancellationToken);
    }

    public async Task<MortgageScenario> AddAsync(MortgageScenario scenario, CancellationToken cancellationToken = default)
    {
        dbContext.MortgageScenarios.Add(scenario);
        await dbContext.SaveChangesAsync(cancellationToken);
        return scenario;
    }

    public async Task UpdateAsync(MortgageScenario scenario, CancellationToken cancellationToken = default)
    {
        var tracked = await dbContext.MortgageScenarios
            .Include(s => s.Disbursements)
            .Include(s => s.Overpayments)
            .FirstOrDefaultAsync(s => s.Id == scenario.Id, cancellationToken)
            ?? throw new InvalidOperationException($"Scenario {scenario.Id} not found.");

        tracked.Name = scenario.Name;

        dbContext.MortgageScenarioDisbursements.RemoveRange(tracked.Disbursements);
        tracked.Disbursements.Clear();
        foreach (var d in scenario.Disbursements)
        {
            tracked.Disbursements.Add(new MortgageScenarioDisbursement { ScenarioId = tracked.Id, TrancheId = d.TrancheId });
        }

        dbContext.MortgageScenarioOverpayments.RemoveRange(tracked.Overpayments);
        tracked.Overpayments.Clear();
        foreach (var o in scenario.Overpayments)
        {
            tracked.Overpayments.Add(new MortgageScenarioOverpayment { ScenarioId = tracked.Id, OverpaymentId = o.OverpaymentId });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(MortgageScenario scenario, CancellationToken cancellationToken = default)
    {
        var tracked = await dbContext.MortgageScenarios
            .Include(s => s.Disbursements)
            .Include(s => s.Overpayments)
            .FirstOrDefaultAsync(s => s.Id == scenario.Id, cancellationToken)
            ?? throw new InvalidOperationException($"Scenario {scenario.Id} not found.");

        dbContext.MortgageScenarios.Remove(tracked);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
