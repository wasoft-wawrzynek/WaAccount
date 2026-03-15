using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.IntegrationTests;

internal static class MortgageWorkflowTestData
{
    public static CreateMortgageRequest CreateMortgageRequest => new()
    {
        Name = "Mortgage workflow integration test",
        TotalInstallments = 270,
        BankMargin = 0.0181m,
        GracePeriodMonths = 6,
        WiborFrequency = WiborFrequency.Wibor6M,
        InstallmentDay = 22,
        LoanStartDate = new DateTime(2023, 3, 22),
        InitialWiborRate = 0.0695m,
        Tranches =
        [
            new CreateMortgageTranche { Amount = 583000m },
            new CreateMortgageTranche { Amount = 200000m }
        ]
    };

    public static IReadOnlyList<TrancheDisbursementData> TrancheDisbursements { get; } =
    [
        new(583000m, new DateTime(2023, 4, 20)),
        new(200000m, new DateTime(2023, 10, 11))
    ];

    // The first value (6.95) matches InitialWiborRate and is still sent as an explicit update
    // to exercise one API call per value from the provided CSV sequence.
    public static IReadOnlyList<decimal> InterestRateChanges { get; } =
    [
        0.0695m,
        0.0566m,
        0.0586m,
        0.0585m,
        0.0579m,
        0.0460m
    ];

    public static IReadOnlyList<OverpaymentData> Overpayments { get; } =
    [
        new(new DateTime(2024, 1, 24), 57000m),
        new(new DateTime(2024, 2, 22), 2000m),
        new(new DateTime(2024, 4, 22), 8000m),
        new(new DateTime(2024, 5, 22), 2000m),
        new(new DateTime(2024, 6, 24), 10000m),
        new(new DateTime(2024, 8, 22), 2000m),
        new(new DateTime(2024, 9, 23), 2000m),
        new(new DateTime(2024, 10, 22), 2000m),
        new(new DateTime(2024, 12, 23), 4000m),
        new(new DateTime(2025, 1, 22), 3000m),
        new(new DateTime(2025, 2, 24), 1500m),
        new(new DateTime(2025, 3, 24), 2500m),
        new(new DateTime(2025, 4, 22), 10000m),
        new(new DateTime(2025, 5, 22), 2000m),
        new(new DateTime(2025, 6, 23), 2000m),
        new(new DateTime(2025, 8, 22), 2000m),
        new(new DateTime(2025, 9, 22), 2260m),
        new(new DateTime(2025, 10, 22), 2860m),
        new(new DateTime(2025, 12, 22), 7880m),
        new(new DateTime(2026, 1, 22), 2940m),
        new(new DateTime(2026, 2, 23), 2960m)
    ];

    public static IReadOnlyList<ExpectedInstallmentData> ExpectedInstallments { get; } =
    [
        new(new DateTime(2023, 5, 22), 4477.44m, 4477.44m, 0.00m, 583000.00m),
        new(new DateTime(2023, 6, 22), 4337.52m, 4337.52m, 0.00m, 583000.00m),
        new(new DateTime(2023, 7, 22), 4197.60m, 4197.60m, 0.00m, 583000.00m),
        new(new DateTime(2023, 8, 22), 4337.52m, 4337.52m, 0.00m, 583000.00m),
        new(new DateTime(2023, 9, 22), 4337.52m, 4337.52m, 0.00m, 583000.00m),
        new(new DateTime(2023, 10, 22), 4029.71m, 4029.71m, 0.00m, 583000.00m),
        new(new DateTime(2023, 11, 22), 6062.79m, 4967.65m, 1095.14m, 783000.00m),
        new(new DateTime(2023, 12, 22), 6062.79m, 4800.68m, 1262.11m, 781904.86m),
        new(new DateTime(2024, 1, 22), 6062.79m, 4952.70m, 1110.09m, 780642.75m),
        new(new DateTime(2024, 2, 22), 5622.71m, 4290.17m, 1332.54m, 722851.73m),
        new(new DateTime(2024, 3, 22), 5605.46m, 4270.40m, 1335.06m, 719519.20m),
        new(new DateTime(2024, 4, 22), 5693.73m, 4678.43m, 1015.30m, 718184.13m),
        new(new DateTime(2024, 5, 22), 5630.87m, 4470.68m, 1160.19m, 709168.83m),
        new(new DateTime(2024, 6, 22), 5614.43m, 4599.11m, 1015.32m, 706008.64m),
        new(new DateTime(2024, 7, 22), 5537.79m, 4090.97m, 1446.82m, 695289.61m),
        new(new DateTime(2024, 8, 22), 5537.79m, 4519.86m, 1017.93m, 693842.79m),
        new(new DateTime(2024, 9, 22), 5519.57m, 4500.20m, 1019.37m, 690824.87m),
        new(new DateTime(2024, 10, 22), 5501.07m, 4186.88m, 1314.19m, 687950.26m),
        new(new DateTime(2024, 11, 22), 5483.38m, 4454.07m, 1029.31m, 684636.07m),
        new(new DateTime(2024, 12, 22), 5483.38m, 4303.91m, 1179.47m, 683606.77m),
        new(new DateTime(2025, 1, 22), 5452.51m, 4272.21m, 1180.30m, 678570.50m),
        new(new DateTime(2025, 2, 22), 5427.85m, 4387.42m, 1040.43m, 674390.19m),
        new(new DateTime(2025, 3, 22), 5418.66m, 3667.45m, 1751.21m, 672132.38m),
        new(new DateTime(2025, 4, 22), 5370.83m, 4034.59m, 1336.24m, 668160.34m),
        new(new DateTime(2025, 5, 22), 5288.68m, 4102.90m, 1185.78m, 656824.10m),
        new(new DateTime(2025, 6, 22), 5272.06m, 4219.10m, 1052.96m, 653638.32m),
        new(new DateTime(2025, 7, 22), 5257.60m, 3929.29m, 1328.31m, 650721.24m),
        new(new DateTime(2025, 8, 22), 5257.60m, 4191.70m, 1065.90m, 649392.93m),
        new(new DateTime(2025, 9, 22), 5240.38m, 4171.91m, 1068.47m, 646327.02m),
        new(new DateTime(2025, 10, 22), 4762.67m, 3387.63m, 1375.04m, 642998.55m),
        new(new DateTime(2025, 11, 22), 4741.06m, 3477.50m, 1263.56m, 638763.52m),
        new(new DateTime(2025, 12, 22), 4741.06m, 3358.66m, 1382.40m, 637499.95m),
        new(new DateTime(2026, 1, 22), 4682.42m, 3420.19m, 1262.23m, 628237.54m),
        new(new DateTime(2026, 2, 22), 4660.91m, 3397.32m, 1263.59m, 624035.31m),
        new(new DateTime(2026, 3, 22), 4660.91m, 2939.45m, 1721.46m, 619921.09m),
        new(new DateTime(2026, 4, 22), 4660.91m, 3365.55m, 1295.36m, 618199.62m),
        new(new DateTime(2026, 5, 22), 4660.91m, 3250.16m, 1410.75m, 616904.26m),
        new(new DateTime(2026, 6, 22), 4660.91m, 3350.81m, 1310.10m, 615493.51m),
        new(new DateTime(2026, 7, 22), 4660.91m, 3235.82m, 1425.09m, 614183.41m),
        new(new DateTime(2026, 8, 22), 4660.91m, 3335.92m, 1324.99m, 612758.32m),
        new(new DateTime(2026, 9, 22), 4660.91m, 3328.71m, 1332.20m, 611433.33m),
        new(new DateTime(2026, 10, 22), 4660.91m, 3214.31m, 1446.60m, 610101.13m),
        new(new DateTime(2026, 11, 22), 4660.91m, 3313.58m, 1347.33m, 608654.54m),
        new(new DateTime(2026, 12, 22), 4660.91m, 3199.59m, 1461.32m, 607307.21m)
    ];

    public static ExpectedInstallmentData LastInstallment => new(new DateTime(2045, 09, 22), 3274.38m, 0, 0, 0);
}

internal sealed record TrancheDisbursementData(decimal Amount, DateTime Date);
internal sealed record OverpaymentData(DateTime Date, decimal Amount);
internal sealed record ExpectedInstallmentData(DateTime PaymentDate, decimal InstallmentAmount, decimal InterestAmount, decimal PrincipalAmount, decimal BalanceBeforeInstallment);
