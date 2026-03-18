namespace WaAccount.Mortgage.Domain.Models;

public record Payment(decimal InstallmentAmount, decimal InterestAmount, decimal PrincipalAmount);