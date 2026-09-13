namespace WaAccount.Investments.Dto;

public record SelfLoanTransaction(
    int Id,
    DateTime Date,
    decimal Amount,
    string? Note
);
