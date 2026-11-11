using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Services;

public sealed record OperationEntries(
    List<InternalOperationEntry> InternalEntries,
    List<ExternalOperationEntry> ExternalEntries);

public sealed record OperationLedgerSnapshot(
    IReadOnlyCollection<Operation> ExistingOperations,
    IReadOnlyDictionary<int, AccountType> AccountKindsById,
    IReadOnlyDictionary<int, string> AccountCurrenciesById);

public sealed class OperationWriteInfrastructure(
    IUserRepository userRepository,
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IInvestmentsLedgerService ledgerService)
{
    public static void EnsureUserId(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException("User id is required.");
        }
    }

    public async Task EnsureUserExistsAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            await userRepository.AddAsync(userId, userId, "unknown", cancellationToken);
        }
    }

    public static DateTime NormalizeDate(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

        return utc;
    }

    public static string? NormalizeNotes(string? notes)
    {
        var normalized = notes?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    public async Task<Dictionary<int, Account>> LoadRequestedAccountsAsync(
        string userId,
        int? sourceAccountId,
        int? destinationAccountId,
        CancellationToken cancellationToken)
    {
        var requestedIds = new HashSet<int>();
        if (sourceAccountId.HasValue)
        {
            requestedIds.Add(sourceAccountId.Value);
        }

        if (destinationAccountId.HasValue)
        {
            requestedIds.Add(destinationAccountId.Value);
        }

        var accounts = await accountRepository.GetByIdsAsync(userId, requestedIds.ToList(), cancellationToken);
        var accountMap = accounts.ToDictionary(item => item.Id);

        if (sourceAccountId.HasValue && !accountMap.ContainsKey(sourceAccountId.Value))
        {
            throw new InvalidOperationException($"Source account {sourceAccountId.Value} not found.");
        }

        if (destinationAccountId.HasValue && !accountMap.ContainsKey(destinationAccountId.Value))
        {
            throw new InvalidOperationException($"Destination account {destinationAccountId.Value} not found.");
        }

        return accountMap;
    }

    public static void EnsureAccountActive(Account? account, int? accountId, string label)
    {
        if (!accountId.HasValue || account is null)
        {
            return;
        }

        if (!account.IsActive)
        {
            throw new InvalidOperationException($"Cannot use archived {label} account {accountId.Value}.");
        }
    }

    public async Task<OperationLedgerSnapshot> LoadLedgerSnapshotAsync(string userId, CancellationToken cancellationToken)
    {
        var existingOperations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(userId, includeInactive: true, cancellationToken);

        return new OperationLedgerSnapshot(
            ExistingOperations: existingOperations,
            AccountKindsById: allAccounts.ToDictionary(item => item.Id, item => item.AccountType),
            AccountCurrenciesById: allAccounts.ToDictionary(item => item.Id, item => item.CurrencyCode));
    }

    public int GetNextOperationId(OperationLedgerSnapshot snapshot)
    {
        return snapshot.ExistingOperations.Count == 0
            ? 1
            : snapshot.ExistingOperations.Max(item => item.Id) + 1;
    }

    public decimal CalculateAccountBalanceBefore(
        OperationLedgerSnapshot snapshot,
        DateTime normalizedDate,
        int operationId,
        int accountId,
        int? excludedOperationId = null)
    {
        var priorOperations = snapshot.ExistingOperations
            .Where(item =>
                (!excludedOperationId.HasValue || item.Id != excludedOperationId.Value) &&
                (item.Date < normalizedDate || (item.Date == normalizedDate && item.Id < operationId)))
            .ToList();

        var priorState = ledgerService.BuildState(priorOperations, snapshot.AccountKindsById);
        return priorState.AccountBalances.TryGetValue(accountId, out var value) ? value : 0m;
    }

    public void ValidateLedgerCanApply(
        OperationLedgerSnapshot snapshot,
        Operation simulatedOperation,
        int? excludedOperationId = null)
    {
        var simulatedOperations = snapshot.ExistingOperations
            .Where(item => !excludedOperationId.HasValue || item.Id != excludedOperationId.Value)
            .Concat([simulatedOperation])
            .ToList();

        ledgerService.BuildState(
            simulatedOperations,
            snapshot.AccountKindsById,
            snapshot.AccountCurrenciesById);
    }

    public async Task<Operation> GetRequiredOperationAsync(
        int operationId,
        string userId,
        CancellationToken cancellationToken)
    {
        return await operationRepository.GetByIdAsync(operationId, userId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {operationId} not found.");
    }

    public Operation CreateOperation(
        int? operationId,
        string userId,
        OperationType type,
        DateTime normalizedDate,
        string? normalizedNotes,
        DateTime createdAt,
        OperationEntries entries)
    {
        return new Operation
        {
            Id = operationId ?? 0,
            UserId = userId,
            Type = type,
            Date = normalizedDate,
            Description = normalizedNotes,
            CreatedAt = createdAt,
            InternalOperationEntries = CloneInternalEntries(entries.InternalEntries),
            ExternalOperationEntries = CloneExternalEntries(entries.ExternalEntries),
        };
    }

    public async Task<int> AddAsync(Operation operation, CancellationToken cancellationToken)
    {
        var saved = await operationRepository.AddAsync(operation, cancellationToken);
        return saved.Id;
    }

    public Task UpdateAsync(Operation operation, CancellationToken cancellationToken)
    {
        return operationRepository.UpdateAsync(operation, cancellationToken);
    }

    private static List<InternalOperationEntry> CloneInternalEntries(
        IReadOnlyCollection<InternalOperationEntry> source)
    {
        return source
            .Select(item => new InternalOperationEntry
            {
                AccountId = item.AccountId,
                Amount = item.Amount,
            })
            .ToList();
    }

    private static List<ExternalOperationEntry> CloneExternalEntries(
        IReadOnlyCollection<ExternalOperationEntry> source)
    {
        return source
            .Select(item => new ExternalOperationEntry
            {
                Amount = item.Amount,
                CurrencyCode = item.CurrencyCode,
            })
            .ToList();
    }
}
