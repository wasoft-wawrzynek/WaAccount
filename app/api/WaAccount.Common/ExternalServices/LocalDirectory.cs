namespace WaAccount.Common.ExternalServices;

/// <summary>
/// The git-ignored folder where fakes write their output (<c>outbox/</c>) and read seed fixtures (<c>fixtures/</c>).
/// </summary>
public sealed class LocalDirectory(string root)
{
    public const string EnvironmentVariable = "WAACCOUNT_LOCAL_DIR";

    public string Root { get; } = root;
    public string Outbox => Path.Combine(Root, "outbox");
    public string Fixtures => Path.Combine(Root, "fixtures");

    /// <summary>
    /// Uses <c>WAACCOUNT_LOCAL_DIR</c> when set, otherwise <c>.local</c> in the repository root found above <paramref name="startDirectory"/>.
    /// </summary>
    public static LocalDirectory Resolve(string? startDirectory = null)
    {
        var configured = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return new LocalDirectory(Path.GetFullPath(configured));
        }

        for (var directory = new DirectoryInfo(startDirectory ?? AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, ".git")) || File.Exists(Path.Combine(directory.FullName, ".git")))
            {
                return new LocalDirectory(Path.Combine(directory.FullName, ".local"));
            }
        }

        throw new InvalidOperationException($"Fake external services need a local folder: set {EnvironmentVariable} or run inside the repository.");
    }

    /// <summary>
    /// Turns an id or name into a safe single path segment.
    /// </summary>
    public static string SafeSegment(string value) => string.Concat(value.Select(c => Path.GetInvalidFileNameChars().Contains(c) || c is '/' or '\\' ? '_' : c));
}
