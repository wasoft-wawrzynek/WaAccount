using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Dto;

public record ExternalTransaction(
    int Id,
    DateTime Date,
    string TransactionType,
    int AccountId,
    string AccountName,
    decimal AmountPln,
    int? SelfLoanId,
    string? SelfLoanName,
    string? Note
);
