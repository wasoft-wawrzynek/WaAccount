using FluentAssertions;

namespace WaAccount.Mortgage.Tests.Integration;

public class FullMortgageSetupTests
{
    [Fact]
    public async Task CanEditAndDeleteOverpayments_ById()
    {
        await using var testContext = TestContext.Create();
        var client = new MortgageFunctionsClient(testContext.Sender, "integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var schedule = await client.GetMortgageScheduleAsync(mortgageId);
        var firstDisbursement = schedule.Disbursements.First();
        await client.RecordDisbursementAsync(mortgageId, firstDisbursement.Id, new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc));

        await client.AddOverpaymentAsync(mortgageId, new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc), 12000m);
        await client.AddOverpaymentAsync(mortgageId, new DateTime(2024, 9, 10, 0, 0, 0, DateTimeKind.Utc), 8000m);

        var afterInsert = await client.GetMortgageScheduleAsync(mortgageId);
        afterInsert.Overpayments.Should().HaveCount(2);

        var firstOverpayment = afterInsert.Overpayments[0];
        var secondOverpayment = afterInsert.Overpayments[1];

        var updatedDate = new DateTime(2024, 7, 5, 0, 0, 0, DateTimeKind.Utc);
        await client.UpdateOverpaymentAsync(mortgageId, firstOverpayment.Id, updatedDate, 15000m);
        await client.DeleteOverpaymentAsync(mortgageId, secondOverpayment.Id);

        var afterChanges = await client.GetMortgageScheduleAsync(mortgageId);
        afterChanges.Overpayments.Should().HaveCount(1);
        afterChanges.Overpayments[0].Id.Should().Be(firstOverpayment.Id);
        afterChanges.Overpayments[0].Amount.Should().Be(15000m);
        afterChanges.Overpayments[0].PaymentDate.Should().Be(updatedDate);
    }

    [Fact]
    public async Task CanSetAndClearDisbursementDate_ById()
    {
        await using var testContext = TestContext.Create();
        var client = new MortgageFunctionsClient(testContext.Sender, "integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var disbursement = (await client.GetMortgageScheduleAsync(mortgageId)).Disbursements.First();

        var firstDate = new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        var updatedDate = new DateTime(2024, 2, 10, 0, 0, 0, DateTimeKind.Utc);

        await client.SetDisbursementDateAsync(mortgageId, disbursement.Id, firstDate);
        await client.SetDisbursementDateAsync(mortgageId, disbursement.Id, updatedDate);

        var afterUpdate = await client.GetMortgageScheduleAsync(mortgageId);
        afterUpdate.Disbursements.Single(x => x.Id == disbursement.Id).DisbursementDate.Should().Be(updatedDate);

        await client.ClearDisbursementDateAsync(mortgageId, disbursement.Id);

        var afterClear = await client.GetMortgageScheduleAsync(mortgageId);
        afterClear.Disbursements.Single(x => x.Id == disbursement.Id).DisbursementDate.Should().BeNull();
    }

    [Fact]
    public async Task BuildExtendedMortgageSchedule_Chronologically_SetsUpInstallmentsCorrectly()
    {
        await using var testContext = TestContext.Create();
        var client = new MortgageFunctionsClient(testContext.Sender, "integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var disbursements = (await client.GetMortgageScheduleAsync(mortgageId)).Disbursements;

        foreach (var action in MortgageWorkflowTestData.ChronologicalActions)
        {
            await ApplyAction(client, mortgageId, disbursements, action);
        }

        var mortgageSchedule = await client.GetMortgageScheduleAsync(mortgageId);
        var entries = mortgageSchedule.Entries.OrderBy(e => e.InstallmentNumber).ToList();
        entries.Count.Should().Be(269);

        VerifyScheduleConsistency(entries);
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

    //    await client.SetInterestRatesAsync(mortgageId, MortgageWorkflowTestData.InitialRateDate, MortgageWorkflowTestData.InterestRateChanges);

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

    private static async Task RecordDisbursement(MortgageFunctionsClient client, int mortgageId, int index, IEnumerable<Dto.Disbursement> disbursementDtos)
    {
        var disbursement = MortgageWorkflowTestData.Disbursements[index];
        var disbursementId = disbursementDtos.Single(t => t.Amount == disbursement.Amount).Id;
        await client.RecordDisbursementAsync(mortgageId, disbursementId, disbursement.Date);
    }

    private static async Task AddOverpayment(MortgageFunctionsClient client, int mortgageId, int index)
    {
        await client.AddOverpaymentAsync(mortgageId, MortgageWorkflowTestData.Overpayments[index].Date, MortgageWorkflowTestData.Overpayments[index].Amount);
    }

    private static async Task AddInterestRateChange(MortgageFunctionsClient client, int mortgageId, int index)
    {
        var rates = MortgageWorkflowTestData.InterestRateChanges.Take(index + 1).ToList();
        await client.SetInterestRatesAsync(mortgageId, MortgageWorkflowTestData.InitialRateDate, rates);
    }

    private static async Task ApplyAction(MortgageFunctionsClient client, int mortgageId, IEnumerable<Dto.Disbursement> disbursementDtos, MortgageWorkflowAction action)
    {
        switch (action.Type)
        {
            case MortgageWorkflowActionType.Disbursement:
                await RecordDisbursement(client, mortgageId, action.Index, disbursementDtos);
                break;
            case MortgageWorkflowActionType.InterestRateChange:
                await AddInterestRateChange(client, mortgageId, action.Index);
                break;
            case MortgageWorkflowActionType.Overpayment:
                await AddOverpayment(client, mortgageId, action.Index);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action.Type), action.Type, null);
        }
    }

    private static void VerifyScheduleConsistency(IEnumerable<Dto.ScheduleEntry> entries)
    {
        var list = entries.ToList();

        list.Should().BeInAscendingOrder(e => e.InstallmentNumber);
        list.Select(e => e.InstallmentNumber).Should().OnlyHaveUniqueItems();
        list.Select(e => (e.PaymentDate.Year, e.PaymentDate.Month)).Should().OnlyHaveUniqueItems();
    }

    private static void VerifyScheduleBeginning(IEnumerable<Dto.ScheduleEntry> entries)
    {
        foreach (var expected in MortgageWorkflowTestData.ExpectedInstallments)
        {
            var actual = entries.First(e => e.PaymentDate == expected.PaymentDate);

            actual.PaymentDate.Should().Be(expected.PaymentDate, $"Installment {expected.PaymentDate} has an incorrect payment date.");
            actual.BalanceBefore.Should().BeApproximately(expected.BalanceBeforeInstallment, 0.001m, $"Installment {expected.PaymentDate} has an incorrect balance before the installment.");
            actual.InstallmentAmount.Should().BeApproximately(expected.InstallmentAmount, 0.001m, $"Installment {expected.PaymentDate} has an incorrect installment amount.");
            actual.InterestAmount.Should().BeApproximately(expected.InterestAmount, 0.001m, $"Installment {expected.PaymentDate} has an incorrect interest amount.");
            actual.PrincipalAmount.Should().BeApproximately(expected.PrincipalAmount, 0.001m, $"Installment {expected.PaymentDate} has an incorrect principal amount.");
        }
    }

    private static void VerifyScheduleEnd(Dto.ScheduleEntry lastEntry)
    {
        lastEntry.PaymentDate.Should().Be(MortgageWorkflowTestData.LastInstallment.PaymentDate);
        lastEntry.InstallmentAmount.Should().Be(MortgageWorkflowTestData.LastInstallment.InstallmentAmount);
    }
}
