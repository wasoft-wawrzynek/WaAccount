# Move from .NET 9 to a supported version

- **Why:** .NET 9 is out of support, so the runtime and its libraries get no more security updates; the deploy build already warns about it. The likely target is .NET 10 (LTS). First check that Static Web Apps managed functions, the Flex Consumption app and the EF Core and Functions packages support it.
- **Where:** `TargetFramework` in `app/api/*/*.csproj` and `ops/google-oauth/GoogleApiAuth.csproj`, `app/api/WaAccount.Api/Dockerfile`, `dotnet-version` in `.github/workflows/`, `ops/cloud-setup/setup.sh`, the runtime version set on the Azure apps, docs that name .NET 9
- **Size:** M · **Track:** Lite
- **Source:** 20261226-public-showcase
