namespace WaAccount.Common.Auth;

public interface IRolesEnricher
{
    /// <summary>Enriches the given roles list for a user identified by <paramref name="userName"/>.</summary>
    Task<IEnumerable<string>> EnrichAsync(string userName, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default);
}
