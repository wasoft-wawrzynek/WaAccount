using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Dto;

public record UpdateAccountRequest(
    string Name,
    string? Description,
    string Currency,
    AccountType AccountType,
    LiquidityType LiquidityType,
    bool IsActive,
    int SortOrder
);
