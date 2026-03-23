using WaAccount.Mortgage.Tests.TestData;

namespace WaAccount.Mortgage.Tests.Integration;

internal static class MortgageEndpointTestHelper
{
    public static async Task<int> CreateMortgageAsync(TestContext context, string userId)
    {
        var client = context.CreateClient(userId);
        return await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
    }

    public static async Task<(int MortgageId, int DisbursementId)> CreatePreparedMortgageAsync(TestContext context, string userId)
    {
        var client = context.CreateClient(userId);
        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var disbursementId = disbursements.First().Id;

        await client.SetDisbursementDateAsync(
            mortgageId,
            disbursementId,
            new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc));

        await client.SetInterestRatesAsync(
            mortgageId,
            new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            [0.06m]);

        return (mortgageId, disbursementId);
    }

    public static async Task<(int MortgageId, int OverpaymentId)> CreateMortgageWithOverpaymentAsync(TestContext context, string userId)
    {
        var client = context.CreateClient(userId);
        var (mortgageId, _) = await CreatePreparedMortgageAsync(context, userId);

        var paymentDate = new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc);
        await client.AddOverpaymentAsync(mortgageId, paymentDate, 12000m);

        var overpayments = await client.GetOverpaymentsAsync(mortgageId);
        var overpaymentId = overpayments.Single().Id;

        return (mortgageId, overpaymentId);
    }
}
