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
}
