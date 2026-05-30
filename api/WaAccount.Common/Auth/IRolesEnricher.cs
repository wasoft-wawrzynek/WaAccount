namespace WaAccount.Common.Auth;

public interface IRolesEnricher
{
    /// <summary>Enriches the given roles list for a user identified by <paramref name="userEmail"/>.</summary>
    Task<IEnumerable<string>> EnrichAsync(string userEmail, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default);
}
