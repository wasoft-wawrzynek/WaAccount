namespace WaAccount.Mortgage.Domain.Models;

public record OverpaymentBreakdown(
    DateTime PaymentDate,
    decimal AccruedInterest,
    decimal PrincipalReduction);