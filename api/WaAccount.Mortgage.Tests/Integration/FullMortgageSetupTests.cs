using FluentAssertions;

namespace WaAccount.Mortgage.Tests.Integration;

public class FullMortgageSetupTests
{
    [Fact]
    public async Task BuildExtendedMortgageSchedule_Chronologically_SetsUpInstallmentsCorrectly()
    {
        await using var testContext = TestContext.Create();
        var client = new MortgageFunctionsClient(testContext.Sender, "integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var tranches = (await client.GetMortgageScheduleAsync(mortgageId)).Tranches;

        // 2023
        await RecordTranche(client, mortgageId, 0, tranches);
        await AddInterestRateChange(client, mortgageId, 1);
        await RecordTranche(client, mortgageId, 1, tranches);
        // 2024
        await AddOverpayment(client, mortgageId, 0);
        await AddOverpayment(client, mortgageId, 1);
        await AddInterestRateChange(client, mortgageId, 2);
        await AddOverpayment(client, mortgageId, 2);
        await AddOverpayment(client, mortgageId, 3);
        await AddOverpayment(client, mortgageId, 4);
        await AddOverpayment(client, mortgageId, 5);
        await AddOverpayment(client, mortgageId, 6);
        await AddInterestRateChange(client, mortgageId, 3);
        await AddOverpayment(client, mortgageId, 7);
        await AddOverpayment(client, mortgageId, 8);
        // 2025
        await AddOverpayment(client, mortgageId, 9);
        await AddOverpayment(client, mortgageId, 10);
        await AddOverpayment(client, mortgageId, 11);
        await AddInterestRateChange(client, mortgageId, 4);
        await AddOverpayment(client, mortgageId, 12);
        await AddOverpayment(client, mortgageId, 13);
        await AddOverpayment(client, mortgageId, 14);
        await AddOverpayment(client, mortgageId, 15);
        await AddOverpayment(client, mortgageId, 16);
        await AddInterestRateChange(client, mortgageId, 5);
        await AddOverpayment(client, mortgageId, 17);
        await AddOverpayment(client, mortgageId, 18);
        // 2026
        await AddOverpayment(client, mortgageId, 19);
        await AddOverpayment(client, mortgageId, 20);

        var mortgageSchedule = await client.GetMortgageScheduleAsync(mortgageId);
        var entries = mortgageSchedule.Entries.OrderBy(e => e.InstallmentNumber).ToList();
        entries.Count.Should().Be(269);
        AssertScheduleConsistency(entries);
        VerifyScheduleBeginning(entries);
        VerifyScheduleEnd(entries.Last());
    }

    //[Fact]
    //public async Task BuildExtendedMortgageSchedule_ByType_SetsUpInstallmentsCorrectly()
    //{
    //    await using var testContext = TestContext.Create();
    //    var client = new MortgageFunctionsClient(testContext.Sender, "integration-user");

    //    var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

    //    var mortgageScheduleBeforeEvents = await client.GetMortgageScheduleAsync(mortgageId);
    //    var trancheIdsByAmount = mortgageScheduleBeforeEvents.Tranches.ToDictionary(t => t.Amount, t => t.Id);

    //    foreach (var tranche in MortgageWorkflowTestData.TrancheDisbursements)
    //    {
    //        var trancheId = trancheIdsByAmount[tranche.Amount];
    //        await client.RecordTrancheDisbursementAsync(mortgageId, trancheId, tranche.Date);
    //    }

    //    foreach (var wiborRate in MortgageWorkflowTestData.InterestRateChanges)
    //    {
    //        await client.AddInterestRateChangeAsync(mortgageId, wiborRate);
    //    }

    //    foreach (var overpayment in MortgageWorkflowTestData.Overpayments)
    //    {
    //        await client.AddOverpaymentAsync(mortgageId, overpayment.Date, overpayment.Amount);
    //    }

    //    var mortgageSchedule = await client.GetMortgageScheduleAsync(mortgageId);

    //    mortgageSchedule.Entries.Count.Should().Be(269);
    //    var entries = mortgageSchedule.Entries.OrderBy(e => e.InstallmentNumber).ToList();
    //    entries.Count.Should().Be(269);
    //    AssertScheduleConsistency(entries);
    //    VerifyScheduleBeginning(entries);
    //    VerifyScheduleEnd(entries.Last());
    //}

    private static async Task RecordTranche(MortgageFunctionsClient client, int mortgageId, int index, IEnumerable<Dto.TrancheDto> trancheDtos)
    {
        var tranche = MortgageWorkflowTestData.TrancheDisbursements[index];
        var trancheId = trancheDtos.Single(t => t.Amount == tranche.Amount).Id;
        await client.RecordTrancheDisbursementAsync(mortgageId, trancheId, tranche.Date);
    }

    private static async Task AddOverpayment(MortgageFunctionsClient client, int mortgageId, int index)
    {
        await client.AddOverpaymentAsync(mortgageId, MortgageWorkflowTestData.Overpayments[index].Date, MortgageWorkflowTestData.Overpayments[index].Amount);
    }

    private static async Task AddInterestRateChange(MortgageFunctionsClient client, int mortgageId, int index)
    {
        await client.AddInterestRateChangeAsync(mortgageId, MortgageWorkflowTestData.InterestRateChanges[index]);
    }

    private static void AssertScheduleConsistency(IEnumerable<Dto.ScheduleEntryDto> entries)
    {
        var list = entries.ToList();

        list.Should().BeInAscendingOrder(e => e.InstallmentNumber);
        list.Select(e => e.InstallmentNumber).Should().OnlyHaveUniqueItems();
        list.Select(e => (e.PaymentDate.Year, e.PaymentDate.Month)).Should().OnlyHaveUniqueItems();
    }

    private static void VerifyScheduleBeginning(IEnumerable<Dto.ScheduleEntryDto> entries)
    {
        foreach (var expected in MortgageWorkflowTestData.ExpectedInstallments)
        {
            var actual = entries.First(e => e.PaymentDate == expected.PaymentDate);

            actual.PaymentDate.Should().Be(expected.PaymentDate, $"Installment {expected.PaymentDate} has an incorrect payment date.");
            actual.OutstandingPrincipal.Should().BeApproximately(expected.BalanceBeforeInstallment, 0.001m, $"Installment {expected.PaymentDate} has an incorrect outstanding principal.");
            actual.InstallmentAmount.Should().BeApproximately(expected.InstallmentAmount, 0.001m, $"Installment {expected.PaymentDate} has an incorrect installment amount.");
            actual.InterestAmount.Should().BeApproximately(expected.InterestAmount, 0.001m, $"Installment {expected.PaymentDate} has an incorrect interest amount.");
            actual.PrincipalAmount.Should().BeApproximately(expected.PrincipalAmount, 0.001m, $"Installment {expected.PaymentDate} has an incorrect principal amount.");
        }
    }

    private static void VerifyScheduleEnd(Dto.ScheduleEntryDto lastEntry)
    {
        lastEntry.PaymentDate.Should().Be(MortgageWorkflowTestData.LastInstallment.PaymentDate);
        lastEntry.InstallmentAmount.Should().Be(MortgageWorkflowTestData.LastInstallment.InstallmentAmount);
    }
}
