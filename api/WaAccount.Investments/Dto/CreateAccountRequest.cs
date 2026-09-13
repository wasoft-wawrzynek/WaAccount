using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Dto;

public record CreateAccountRequest(
    string Name,
    string? Description,
    string Currency,
    AccountType AccountType,
    LiquidityType LiquidityType,
    int SortOrder
);
