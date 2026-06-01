namespace WaAccount.Common.Auth;

public interface IRolesEnricher
{
    /// <summary>Enriches the given roles list for a user identified by <paramref name="userId"/>.</summary>
    Task<IEnumerable<string>> EnrichAsync(string userId, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default);
}
