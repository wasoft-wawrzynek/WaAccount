namespace WaAccount.LocalSeed.Seeders;

/// <summary>
/// The synthetic user the local stack logs in as (SWA emulator, Playwright).
/// </summary>
public static class SeedUser
{
    public const string Id = "test-user-id";
    public const string Name = "test-user@wa.local";
    public const string IdentityProvider = "github";
}
