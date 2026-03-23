using FluentAssertions;

namespace WaAccount.Mortgage.Tests.Integration;

public class FullMortgageSetupTests
{
    [Fact]
    public async Task BuildExtendedMortgageSchedule_Chronologically_SetsUpInstallmentsCorrectly()
    {
        await using var testContext = TestContext.Create();
        var client = testContext.CreateClient("integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var disbursements = await client.GetDisbursementsAsync(mortgageId);

        foreach (var action in MortgageWorkflowTestData.ChronologicalActions)
        {
            await ApplyAction(client, mortgageId, disbursements, action);
        }

        var finalDisbursements = await client.GetDisbursementsAsync(mortgageId);
        var finalOverpayments = await client.GetOverpaymentsAsync(mortgageId);
        var finalRateChanges = await client.GetRateChangesAsync(mortgageId);

        finalDisbursements.Should().HaveCount(MortgageWorkflowTestData.Disbursements.Count);
        finalDisbursements.Should().AllSatisfy(d => d.DisbursementDate.Should().NotBeNull());
        finalOverpayments.Should().HaveCount(MortgageWorkflowTestData.Overpayments.Count);
        finalRateChanges.RateChanges.Should().HaveCount(MortgageWorkflowTestData.InterestRateChanges.Count);
    }

    [Fact]
    public async Task BuildExtendedMortgageSchedule_ByType_SetsUpInstallmentsCorrectly()
    {
        await using var testContext = TestContext.Create();
        var client = testContext.CreateClient("integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        var trancheIdsByAmount = (await client.GetDisbursementsAsync(mortgageId)).ToDictionary(t => t.Amount, t => t.Id);

        foreach (var tranche in MortgageWorkflowTestData.Disbursements)
        {
            var trancheId = trancheIdsByAmount[tranche.Amount];
            await client.SetDisbursementDateAsync(mortgageId, trancheId, tranche.Date);
        }

        await client.SetInterestRatesAsync(mortgageId, MortgageWorkflowTestData.InitialRateDate, MortgageWorkflowTestData.InterestRateChanges);

        foreach (var overpayment in MortgageWorkflowTestData.Overpayments)
        {
            await client.AddOverpaymentAsync(mortgageId, overpayment.Date, overpayment.Amount);
        }

        var finalDisbursements = await client.GetDisbursementsAsync(mortgageId);
        var finalOverpayments = await client.GetOverpaymentsAsync(mortgageId);
        var finalRateChanges = await client.GetRateChangesAsync(mortgageId);

        finalDisbursements.Should().HaveCount(MortgageWorkflowTestData.Disbursements.Count);
        finalDisbursements.Should().AllSatisfy(d => d.DisbursementDate.Should().NotBeNull());
        finalOverpayments.Should().HaveCount(MortgageWorkflowTestData.Overpayments.Count);
        finalRateChanges.RateChanges.Should().HaveCount(MortgageWorkflowTestData.InterestRateChanges.Count);
    }

    private static async Task RecordDisbursement(MortgageFunctionsClient client, int mortgageId, int index, IEnumerable<Dto.Disbursement> disbursementDtos)
    {
        var disbursement = MortgageWorkflowTestData.Disbursements[index];
        var disbursementId = disbursementDtos.Single(t => t.Amount == disbursement.Amount).Id;
        await client.SetDisbursementDateAsync(mortgageId, disbursementId, disbursement.Date);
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
}
