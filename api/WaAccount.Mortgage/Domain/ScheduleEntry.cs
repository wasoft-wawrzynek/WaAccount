namespace WaAccount.Mortgage.Domain;

public record ScheduleEntry(
    int InstallmentNumber,
    DateTime PaymentDate,
    decimal BalanceBefore,
    Payment Payment,
    int DaysInPeriod,
    decimal AnnualInterestRate,
    bool IsGracePeriod);
