using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Dto;

public record Transaction(
    int Id,
    DateTime Date,
    string TransactionType,
    int? AccountId,
    string? AccountName,
    int? TargetAccountId,
    string? TargetAccountName,
    decimal AmountPln,
    decimal? AmountForeign,
    int? SelfLoanId,
    string? SelfLoanName,
    string? Note
);
