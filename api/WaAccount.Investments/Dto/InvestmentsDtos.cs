using System.Text.Json.Serialization;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Dto;

public record AccountDto(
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

public record CreateAccountRequest(
    string Name,
    string? Description,
    string Currency,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] AccountType AccountType,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] LiquidityType LiquidityType,
    int SortOrder
);

public record UpdateAccountRequest(
    string Name,
    string? Description,
    string Currency,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] AccountType AccountType,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] LiquidityType LiquidityType,
    bool IsActive,
    int SortOrder
);

public record TransactionDto(
    int Id,
    DateTime Date,
    string TransactionType,
    int? AccountId,
    string? AccountName,
    int? TargetAccountId,
    string? TargetAccountName,
    decimal AmountPln,
    decimal? AmountForeign,
    string? Note
);

public record RecordExternalDepositRequest(
    DateTime Date,
    decimal AmountPln,
    string? Note
);

public record RecordExternalWithdrawalRequest(
    DateTime Date,
    decimal AmountPln,
    string? Note
);

public record RecordInternalTransferRequest(
    DateTime Date,
    int SourceAccountId,
    int TargetAccountId,
    decimal AmountPln,
    decimal? TargetAmountForeign,
    string? Note
);

public record RecordInterestCreditRequest(
    DateTime Date,
    decimal AmountPln,
    decimal? AmountForeign,
    string? Note
);

public record RecordPortfolioSnapshotRequest(
    DateTime Date,
    decimal? ValueForeign,
    string? Note
);

public record PortfolioSummaryDto(
    decimal TotalValuePln,
    IReadOnlyList<AccountSummaryDto> Accounts
);

public record AccountSummaryDto(
    int Id,
    string Name,
    string Currency,
    string AccountType,
    string LiquidityType,
    decimal CurrentValuePln,
    decimal? CurrentValueForeign
);

public record DiversificationDto(
    decimal TotalValuePln,
    decimal PlnValuePln,
    decimal ForeignValuePln,
    IReadOnlyList<CurrencyBreakdownDto> ByCurrency,
    IReadOnlyList<LiquidityBreakdownDto> ByLiquidity,
    IReadOnlyList<TypeBreakdownDto> ByType
);

public record CurrencyBreakdownDto(string Currency, decimal ValuePln, decimal Percentage);
public record LiquidityBreakdownDto(string LiquidityType, decimal ValuePln, decimal Percentage);
public record TypeBreakdownDto(string AccountType, decimal ValuePln, decimal Percentage);

public record ProfitabilityDto(
    IReadOnlyList<AccountProfitabilityDto> Accounts
);

public record AccountProfitabilityDto(
    int AccountId,
    string AccountName,
    string Currency,
    IReadOnlyList<YearProfitabilityDto> YearlyResults
);

public record YearProfitabilityDto(
    int Year,
    decimal StartValuePln,
    decimal EndValuePln,
    decimal NetInvestedPln,
    decimal GainLossPln,
    decimal? ReturnPercent
);

public record SelfLoanDto(
    int Id,
    string Name,
    decimal InterestRatePercent,
    decimal CurrentBalance,
    bool IsActive
);

public record SelfLoanTransactionDto(
    int Id,
    DateTime Date,
    decimal Amount,
    string? Note
);

public record CreateSelfLoanRequest(
    string Name,
    decimal? InterestRatePercent
);

public record RecordSelfLoanRepaymentRequest(
    DateTime Date,
    decimal Amount,
    string? Note
);

public record RecordSelfLoanWithdrawalRequest(
    DateTime Date,
    decimal Amount,
    string? Note
);

public record AccountAccessDto(
    int Id,
    string SharedWithUserId
);

public record GrantAccountAccessRequest(
    string SharedWithUserId
);

public record ReorderAccountsRequest(
    IReadOnlyList<int> OrderedIds
);

public record UpdateSelfLoanRequest(
    string Name,
    decimal InterestRatePercent,
    bool IsActive
);
