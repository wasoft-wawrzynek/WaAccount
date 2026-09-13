using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Dto;

public record Account(
    int Id,
    string Name,
    string? Description,
    string Currency,
    string AccountType,
    string LiquidityType,
    bool IsActive,
    int SortOrder,
    decimal CurrentValuePln,
    decimal? CurrentValueForeign,
    bool IsReadOnly
);
