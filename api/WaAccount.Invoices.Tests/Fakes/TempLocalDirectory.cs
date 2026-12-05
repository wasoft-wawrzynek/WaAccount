using WaAccount.Common.ExternalServices;

namespace WaAccount.Invoices.Tests.Fakes;

public sealed class TempLocalDirectory : IDisposable
{
    public LocalDirectory Directory { get; } = new(Path.Combine(Path.GetTempPath(), "waaccount-tests", Guid.NewGuid().ToString("N")));

    public void Dispose()
    {
        if (System.IO.Directory.Exists(Directory.Root))
        {
            System.IO.Directory.Delete(Directory.Root, recursive: true);
        }
    }
}

public sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}
