using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using WaAccount.Mortgage.Database;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Domain;
using WaAccount.Mortgage.Mappers;
using WaAccount.Mortgage.Snapshots;
using DbModels = WaAccount.Mortgage.Database.Models;
using DomainModels = WaAccount.Mortgage.Domain.Models;

namespace WaAccount.Mortgage.Services;

public interface IMortgageProjectionService
{
    /// <summary>
    /// Loads the user's mortgage into a snapshot. Throws when the mortgage is not found.
    /// </summary>
    Task<MortgageSnapshot> LoadSnapshotAsync(int mortgageId, string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates the repayment schedule for the snapshot and stores overpayment breakdowns on it; empty when there are no disbursements or rates.
    /// </summary>
    ScheduleGenerationResult Calculate(MortgageSnapshot snapshot);

    /// <summary>
    /// Saves the snapshot and the main schedule, then recalculates the alternative scenarios, in one transaction.
    /// </summary>
    Task PersistAsync(MortgageSnapshot snapshot, ScheduleGenerationResult projection, CancellationToken cancellationToken = default);
}

public class MortgageProjectionService(MortgageDbContext dbContext, IMortgageRepository mortgageRepository, IScenarioRepository scenarioRepository) : IMortgageProjectionService
{
    private readonly ScheduleGenerator scheduleGenerator = new();

    public async Task<MortgageSnapshot> LoadSnapshotAsync(int mortgageId, string userId, CancellationToken cancellationToken = default)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(mortgageId, userId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {mortgageId} not found.");

        var snapshot = new MortgageSnapshot
        {
            MortgageId = mortgage.Id,
            UserId = userId,
            Name = mortgage.Name,
            TotalInstallments = mortgage.TotalInstallments,
            GracePeriodMonths = mortgage.GracePeriodMonths,
            WiborFrequency = mortgage.WiborFrequency,
            BankMargin = mortgage.BankMargin,
            InstallmentDay = mortgage.InstallmentDay
        };

        snapshot.Disbursements.AddRange(mortgage.Disbursements
            .OrderBy(d => d.Id)
            .Select(d => new DisbursementSnapshot
            {
                Id = d.Id,
                Amount = d.Amount,
                DisbursementDate = d.DisbursementDate.HasValue
                    ? DateTime.SpecifyKind(d.DisbursementDate.Value, DateTimeKind.Utc)
                    : null,
                CreatedAt = d.CreatedAt
            }));

        snapshot.InterestRateChanges.AddRange(mortgage.InterestRateChanges
            .OrderBy(change => change.EffectiveDate)
            .ThenBy(change => change.Id)
            .Select(change => new InterestRateChangeSnapshot
            {
                Id = change.Id,
                NewWiborRate = change.NewWiborRate,
                EffectiveDate = DateTime.SpecifyKind(change.EffectiveDate, DateTimeKind.Utc),
                CreatedAt = change.CreatedAt
            }));

        snapshot.Overpayments.AddRange(mortgage.Overpayments
            .OrderBy(overpayment => overpayment.PaymentDate)
            .ThenBy(overpayment => overpayment.Id)
            .Select(overpayment => new OverpaymentSnapshot
            {
                Id = overpayment.Id,
                Amount = overpayment.Amount,
                PaymentDate = DateTime.SpecifyKind(overpayment.PaymentDate, DateTimeKind.Utc),
                AccruedInterest = overpayment.AccruedInterest,
                PrincipalReduction = overpayment.PrincipalReduction,
                CreatedAt = overpayment.CreatedAt
            }));

        return snapshot;
    }

    public ScheduleGenerationResult Calculate(MortgageSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var context = BuildContext(snapshot);
        if (context.Disbursements.Count == 0 || context.InterestRateChanges.Count == 0)
        {
            ResetOverpaymentBreakdowns(snapshot);
            return new ScheduleGenerationResult();
        }

        var projection = scheduleGenerator.Generate(context);
        ApplyOverpaymentBreakdowns(snapshot, projection.OverpaymentBreakdowns);
        return projection;
    }

    public async Task PersistAsync(MortgageSnapshot snapshot, ScheduleGenerationResult projection, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(projection);

        var shouldUseTransaction = !string.Equals(
            dbContext.Database.ProviderName,
            "Microsoft.EntityFrameworkCore.InMemory",
            StringComparison.Ordinal);

        IDbContextTransaction? transaction = null;

        try
        {
            if (shouldUseTransaction)
            {
                transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            }

            var mortgage = await dbContext.Mortgages
                .AsSplitQuery()
                .Include(item => item.Users)
                .Include(item => item.Disbursements)
                .Include(item => item.InterestRateChanges)
                .Include(item => item.Overpayments)
                .FirstOrDefaultAsync(
                    item => item.Id == snapshot.MortgageId && item.Users.Any(user => user.Id == snapshot.UserId),
                    cancellationToken)
                ?? throw new InvalidOperationException($"Mortgage {snapshot.MortgageId} not found.");

            ApplySnapshot(mortgage, snapshot);
            await dbContext.SaveChangesAsync(cancellationToken);

            var entries = projection.Entries
                .OrderBy(entry => entry.InstallmentNumber)
                .Select(entry => entry.ToDb(snapshot.MortgageId, snapshot.BankMargin))
                .ToList();

            await scenarioRepository.ReplaceScheduleAsync(snapshot.MortgageId, true, "Main", entries, cancellationToken);

            await RecalculateAlternativeScenariosAsync(mortgage, snapshot, cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private async Task RecalculateAlternativeScenariosAsync(DbModels.Mortgage mortgage, MortgageSnapshot snapshot, CancellationToken cancellationToken)
    {
        var altScenarios = await dbContext.Scenarios
            .Include(s => s.Disbursements)
            .Include(s => s.Overpayments)
            .Include(s => s.Entries)
            .Where(s => s.MortgageId == snapshot.MortgageId && !s.IsMain)
            .ToListAsync(cancellationToken);

        foreach (var altScenario in altScenarios)
        {
            var altContext = ScheduleContextBuilder.FromDatabase()
                .FromMortgage(mortgage)
                .WithDisbursements(altScenario.Disbursements)
                .WithOverpayments(altScenario.Overpayments)
                .Build();

            dbContext.Installments.RemoveRange(altScenario.Entries);
            altScenario.Entries.Clear();

            if (altContext.Disbursements.Count > 0 && altContext.InterestRateChanges.Count > 0)
            {
                var altResult = scheduleGenerator.Generate(altContext);
                var altEntries = altResult.Entries
                    .OrderBy(e => e.InstallmentNumber)
                    .Select(e => e.ToDb(snapshot.MortgageId, snapshot.BankMargin))
                    .ToList();

                foreach (var entry in altEntries)
                {
                    entry.ScenarioId = altScenario.Id;
                    altScenario.Entries.Add(entry);
                }
            }
        }

        if (altScenarios.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static ScheduleContext BuildContext(MortgageSnapshot snapshot)
    {
        return new ScheduleContext
        {
            TotalInstallments = snapshot.TotalInstallments,
            GracePeriodMonths = snapshot.GracePeriodMonths,
            InstallmentDay = snapshot.InstallmentDay,
            Disbursements = snapshot.Disbursements
                .Where(tranche => tranche.DisbursementDate.HasValue)
                .Select(tranche => new DomainModels.Disbursement(tranche.DisbursementDate!.Value, tranche.Amount))
                .OrderBy(disbursement => disbursement.Date)
                .ToList(),
            InterestRateChanges = snapshot.InterestRateChanges
                .OrderBy(change => change.EffectiveDate)
                .ThenBy(change => change.Id)
                .Select(change => new DomainModels.InterestRateChange(change.EffectiveDate, change.NewWiborRate + snapshot.BankMargin))
                .ToList(),
            Overpayments = snapshot.Overpayments
                .OrderBy(overpayment => overpayment.PaymentDate)
                .ThenBy(overpayment => overpayment.Id)
                .Select(overpayment => new DomainModels.Overpayment(overpayment.PaymentDate, overpayment.Amount))
                .ToList()
        };
    }

    private static void ResetOverpaymentBreakdowns(MortgageSnapshot snapshot)
    {
        foreach (var overpayment in snapshot.Overpayments)
        {
            overpayment.AccruedInterest = 0m;
            overpayment.PrincipalReduction = 0m;
        }
    }

    private static void ApplyOverpaymentBreakdowns(MortgageSnapshot snapshot, IReadOnlyList<DomainModels.OverpaymentBreakdown> breakdowns)
    {
        var breakdownsByDate = breakdowns.ToDictionary(breakdown => breakdown.PaymentDate);

        foreach (var overpayment in snapshot.Overpayments)
        {
            if (!breakdownsByDate.TryGetValue(overpayment.PaymentDate, out var breakdown))
            {
                throw new InvalidOperationException($"Missing overpayment breakdown for {overpayment.PaymentDate:yyyy-MM-dd}.");
            }

            overpayment.AccruedInterest = breakdown.AccruedInterest;
            overpayment.PrincipalReduction = breakdown.PrincipalReduction;
        }
    }

    private void ApplySnapshot(DbModels.Mortgage mortgage, MortgageSnapshot snapshot)
    {
        foreach (var snapshotTranche in snapshot.Disbursements)
        {
            var trackedTranche = mortgage.Disbursements.FirstOrDefault(item => item.Id == snapshotTranche.Id)
                ?? throw new InvalidOperationException($"Disbursement {snapshotTranche.Id} not found for mortgage {snapshot.MortgageId}.");

            trackedTranche.DisbursementDate = snapshotTranche.DisbursementDate;
        }

        dbContext.InterestRateChanges.RemoveRange(mortgage.InterestRateChanges);
        mortgage.InterestRateChanges.Clear();

        foreach (var snapshotRate in snapshot.InterestRateChanges.OrderBy(change => change.EffectiveDate))
        {
            mortgage.InterestRateChanges.Add(new DbModels.InterestRateChange
            {
                MortgageId = mortgage.Id,
                NewWiborRate = snapshotRate.NewWiborRate,
                EffectiveDate = snapshotRate.EffectiveDate,
                CreatedAt = snapshotRate.CreatedAt
            });
        }

        var snapshotOverpaymentsById = snapshot.Overpayments
            .Where(item => item.Id.HasValue)
            .ToDictionary(item => item.Id!.Value);

        var trackedOverpaymentsToRemove = mortgage.Overpayments
            .Where(item => !snapshotOverpaymentsById.ContainsKey(item.Id))
            .ToList();

        if (trackedOverpaymentsToRemove.Count > 0)
        {
            dbContext.Overpayments.RemoveRange(trackedOverpaymentsToRemove);
        }

        foreach (var trackedOverpayment in mortgage.Overpayments.Where(item => snapshotOverpaymentsById.ContainsKey(item.Id)))
        {
            var snapshotOverpayment = snapshotOverpaymentsById[trackedOverpayment.Id];
            trackedOverpayment.Amount = snapshotOverpayment.Amount;
            trackedOverpayment.PaymentDate = snapshotOverpayment.PaymentDate;
            trackedOverpayment.AccruedInterest = snapshotOverpayment.AccruedInterest;
            trackedOverpayment.PrincipalReduction = snapshotOverpayment.PrincipalReduction;
        }

        foreach (var snapshotOverpayment in snapshot.Overpayments.Where(item => !item.Id.HasValue))
        {
            mortgage.Overpayments.Add(new DbModels.Overpayment
            {
                MortgageId = mortgage.Id,
                Amount = snapshotOverpayment.Amount,
                PaymentDate = snapshotOverpayment.PaymentDate,
                AccruedInterest = snapshotOverpayment.AccruedInterest,
                PrincipalReduction = snapshotOverpayment.PrincipalReduction,
                CreatedAt = snapshotOverpayment.CreatedAt
            });
        }
    }
}