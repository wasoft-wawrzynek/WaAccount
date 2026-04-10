using WaAccount.Mortgage.Tests.TestData;

namespace WaAccount.Mortgage.Tests.Integration;

internal static class MortgageEndpointTestHelper
{
    public static async Task<int> CreateMortgageAsync(TestContext context, string userId)
    {
        var client = context.CreateMortgageClient(userId);
        return await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
    }

    public static async Task<(int MortgageId, int DisbursementId)> CreatePreparedMortgageAsync(TestContext context, string userId)
    {
        var mortgageClient = context.CreateMortgageClient(userId);
        var disbursementClient = context.CreateDisbursementClient(userId);
        var rateClient = context.CreateRateClient(userId);

        var mortgageId = await mortgageClient.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        var disbursements = await disbursementClient.GetDisbursementsAsync(mortgageId);
        var disbursementId = disbursements.First().Id;

        await disbursementClient.SetDisbursementDateAsync(
            mortgageId,
            disbursementId,
            new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc));

        await rateClient.SetInterestRatesAsync(
            mortgageId,
            new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            [0.06m]);

        return (mortgageId, disbursementId);
    }

    public static async Task<(int MortgageId, int OverpaymentId)> CreateMortgageWithOverpaymentAsync(TestContext context, string userId)
    {
        var overpaymentClient = context.CreateOverpaymentClient(userId);
        var (mortgageId, _) = await CreatePreparedMortgageAsync(context, userId);

        var paymentDate = new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc);
        await overpaymentClient.AddOverpaymentAsync(mortgageId, paymentDate, 12000m);

        var overpayments = await overpaymentClient.GetOverpaymentsAsync(mortgageId);
        var overpaymentId = overpayments.Single().Id;

        return (mortgageId, overpaymentId);
    }
}
