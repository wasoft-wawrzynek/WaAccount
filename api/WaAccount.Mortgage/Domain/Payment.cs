namespace WaAccount.Mortgage.Domain;

public record Payment(decimal InstallmentAmount, decimal InterestAmount, decimal PrincipalAmount);