using Microsoft.Extensions.Configuration;

namespace WaAccount.Common.ExternalServices;

/// <summary>
/// Per-service switches to replace external services with local fakes (<c>ExternalServices__&lt;Service&gt;__UseFake</c>). A missing switch means the real service.
/// </summary>
public class ExternalServicesOptions
{
    public const string SectionName = "ExternalServices";

    public ExternalServiceOptions Google { get; set; } = new();
    public ExternalServiceOptions Email { get; set; } = new();
    public ExternalServiceOptions Nbp { get; set; } = new();

    public static ExternalServicesOptions From(IConfiguration configuration) => configuration.GetSection(SectionName).Get<ExternalServicesOptions>() ?? new();
}

public class ExternalServiceOptions
{
    public bool UseFake { get; set; }
}
