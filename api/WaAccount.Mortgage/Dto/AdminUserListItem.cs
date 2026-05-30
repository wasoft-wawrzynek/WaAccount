namespace WaAccount.Mortgage.Dto;

public class AdminUserListItem
{
    public string UserId { get; init; } = null!;
    public string Email { get; init; } = null!;
    public string IdentityProvider { get; init; } = null!;
    public int MortgageCount { get; init; }
}
