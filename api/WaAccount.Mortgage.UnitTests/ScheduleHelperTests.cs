using FluentAssertions;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.UnitTests;

public class ScheduleHelperTests
{
    [Theory]
    [InlineData(783000, 0.0747, 263, 6062.79)]
    [InlineData(722851.73, 0.0747, 260, 5622.71)]
    [InlineData(719519.2, 0.0747, 259, 5605.46)]
    [InlineData(718184.13, 0.0767, 258, 5693.73)]
    [InlineData(709168.83, 0.0767, 257, 5630.87)]
    [InlineData(706008.64, 0.0767, 256, 5614.43)]
    [InlineData(695289.61, 0.0767, 255, 5537.79)]
    [InlineData(690824.87, 0.0767, 253, 5519.57)]
    [InlineData(687950.26, 0.0766, 252, 5501.07)]
    [InlineData(684636.07, 0.0766, 251, 5483.38)]
    [InlineData(678570.50, 0.0766, 249, 5452.51)]
    [InlineData(674390.19, 0.0766, 248, 5427.85)]
    [InlineData(672132.38, 0.0766, 247, 5418.66)]
    [InlineData(668160.34, 0.076, 246, 5370.83)]
    [InlineData(656824.10, 0.076, 245, 5288.68)]
    [InlineData(653638.32, 0.076, 244, 5272.06)]
    [InlineData(650721.24, 0.076, 243, 5257.60)]
    [InlineData(646327.02, 0.076, 241, 5240.38)]
    [InlineData(642998.55, 0.0641, 240, 4762.67)]
    [InlineData(638763.52, 0.0641, 239, 4741.06)]
    [InlineData(628237.54, 0.0641, 237, 4682.42)]
    [InlineData(624035.31, 0.0641, 236, 4660.91)]
    [InlineData(619921.09, 0.0641, 235, 4640.03)]

    public void CalculateAnnuityInstallment_ReturnsCorrectInstallment(decimal loanBalance, decimal annualRate, int installments, decimal expected)
    {
        var result = ScheduleHelper.CalculateAnnuityInstallment(loanBalance, annualRate, installments);

        result.Should().BeApproximately(expected, precision: 0.01m);
    }

    [Theory]
    [InlineData(583000, 0.0876, "2023-04-20", "2023-05-22", 4477.44)]
    [InlineData(583000, 0.0876, "2023-05-22", "2023-06-22", 4337.52)]
    [InlineData(583000, 0.0876, "2023-06-22", "2023-07-22", 4197.6)]
    [InlineData(583000, 0.0876, "2023-07-22", "2023-08-22", 4337.52)]
    [InlineData(583000, 0.0876, "2023-08-22", "2023-09-22", 4337.52)]
    [InlineData(583000, 0.0747, "2023-09-22", "2023-10-11", 2266.99)]
    [InlineData(783000, 0.0747, "2023-10-11", "2023-10-22", 1762.72)]
    [InlineData(783000, 0.0747, "2023-10-22", "2023-11-22", 4967.65)]
    [InlineData(781904.86, 0.0747, "2023-11-22", "2023-12-22", 4800.68)]
    [InlineData(780642.75, 0.0747, "2023-12-22", "2024-01-22", 4952.70)]
    [InlineData(779532.66, 0.0747, "2024-01-22", "2024-01-24", 319.07)]
    [InlineData(722851.73, 0.0747, "2024-01-24", "2024-02-22", 4290.17)]
    [InlineData(719519.20, 0.0747, "2024-02-22", "2024-03-22", 4270.40)]
    [InlineData(718184.13, 0.0767, "2024-03-22", "2024-04-22", 4678.43)]
    [InlineData(709168.83, 0.0767, "2024-04-22", "2024-05-22", 4470.68)]
    [InlineData(706008.64, 0.0767, "2024-05-22", "2024-06-22", 4599.11)]
    [InlineData(704993.32, 0.0767, "2024-06-22", "2024-06-24", 296.29)]
    [InlineData(695289.61, 0.0767, "2024-06-24", "2024-07-22", 4090.97)]
    [InlineData(693842.79, 0.0767, "2024-07-22", "2024-08-22", 4519.86)]
    [InlineData(690824.87, 0.0767, "2024-08-22", "2024-09-22", 4500.20)]
    [InlineData(689805.50, 0.0766, "2024-09-22", "2024-09-23", 144.76)]
    [InlineData(687950.26, 0.0766, "2024-09-23", "2024-10-22", 4186.88)]
    [InlineData(684636.07, 0.0766, "2024-10-22", "2024-11-22", 4454.07)]
    [InlineData(683606.77, 0.0766, "2024-11-22", "2024-12-22", 4303.91)]
    [InlineData(682427.30, 0.0766, "2024-12-22", "2024-12-23", 143.22)]
    [InlineData(678570.50, 0.0766, "2024-12-23", "2025-01-22", 4272.21)]
    [InlineData(674390.19, 0.0766, "2025-01-22", "2025-02-22", 4387.42)]
    [InlineData(673349.76, 0.0766, "2025-02-22", "2025-02-24", 282.62)]
    [InlineData(672132.38, 0.0766, "2025-02-24", "2025-03-22", 3667.45)]
    [InlineData(670381.17, 0.076, "2025-03-22", "2025-03-24", 279.17)]
    [InlineData(668160.34, 0.076, "2025-03-24", "2025-04-22", 4034.59)]
    [InlineData(656824.10, 0.076, "2025-04-22", "2025-05-22", 4102.90)]
    [InlineData(653638.32, 0.076, "2025-05-22", "2025-06-22", 4219.10)]
    [InlineData(652585.36, 0.076, "2025-06-22", "2025-06-23", 135.88)]
    [InlineData(650721.24, 0.076, "2025-06-23", "2025-07-22", 3929.29)]
    [InlineData(649392.93, 0.076, "2025-07-22", "2025-08-22", 4191.70)]
    [InlineData(646327.02, 0.076, "2025-08-22", "2025-09-22", 4171.91)]
    [InlineData(642998.55, 0.0641, "2025-09-22", "2025-10-22", 3387.63)]
    [InlineData(638763.52, 0.0641, "2025-10-22", "2025-11-22", 3477.50)]
    [InlineData(637499.95, 0.0641, "2025-11-22", "2025-12-22", 3358.66)]
    public void CalculateInterest_ReturnsCorrectAmount(decimal balance, decimal annualRate, string previousPaymentStr, string currentPaymentStr, decimal expected)
    {
        var previousPayment = DateTime.Parse(previousPaymentStr);
        var currentPayment = DateTime.Parse(currentPaymentStr);
        
        var result = ScheduleHelper.CalculateInterest(balance, annualRate, previousPayment, currentPayment);
        result.Should().BeApproximately(expected, precision: 0.01m);
    }
}
