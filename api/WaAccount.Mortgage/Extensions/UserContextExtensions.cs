using WaAccount.Common.Auth;

namespace WaAccount.Mortgage.Extensions;

public static class UserContextExtensions
{
    private const string AdminRole = "admin";

    public static bool IsAdmin(this UserContext userContext) => userContext.IsInRole(AdminRole);
}