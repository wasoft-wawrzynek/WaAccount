namespace WaAccount.LocalSeed;

public sealed record SeedCommandLine(string Scenario, bool AllowRemote)
{
    public const string Usage = "Usage: dotnet run --project app/api/WaAccount.LocalSeed -- --scenario <empty|default> [--allow-remote]";

    public static bool TryParse(string[] args, out SeedCommandLine commandLine, out string? error)
    {
        commandLine = new SeedCommandLine(string.Empty, false);
        error = null;
        string? scenario = null;
        var allowRemote = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--scenario" when i + 1 < args.Length:
                    scenario = args[++i];
                    break;
                case "--allow-remote":
                    allowRemote = true;
                    break;
                default:
                    error = $"Unknown or incomplete argument '{args[i]}'.";
                    return false;
            }
        }

        if (string.IsNullOrWhiteSpace(scenario))
        {
            error = "Missing --scenario.";
            return false;
        }

        commandLine = new SeedCommandLine(scenario, allowRemote);
        return true;
    }
}
