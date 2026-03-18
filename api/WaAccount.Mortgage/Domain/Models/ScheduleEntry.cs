namespace WaAccount.Mortgage.Domain.Models;

public record ScheduleEntry(
    int InstallmentNumber,
    DateTime PaymentDate,
    decimal BalanceBefore,
    Payment Payment,
    int DaysInPeriod,
    decimal AnnualInterestRate,
    bool IsGracePeriod);
