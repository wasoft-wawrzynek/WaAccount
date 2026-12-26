namespace WaAccount.Investments.Configuration;

public class InvestmentsOptions
{
    public const string SectionName = "Investments";

    public decimal SelfLoanInterestRate { get; set; } = 0m;
}
