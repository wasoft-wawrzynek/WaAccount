using WaAccount.Mortgage.Tests.TestData;

namespace WaAccount.Mortgage.Tests.Integration;

internal static class MortgageEndpointTestHelper
{
    public static async Task<int> CreateMortgageAsync(TestContext context)
    {
        return await context.Mortgages.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
    }

    public static async Task<(int MortgageId, int DisbursementId)> CreatePreparedMortgageAsync(TestContext context)
    {
        var mortgageId = await context.Mortgages.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        var disbursements = await context.Disbursements.GetDisbursementsAsync(mortgageId);
        var disbursementId = disbursements.First().Id;

        await context.Disbursements.SetDisbursementDateAsync(
            mortgageId,
            disbursementId,
            new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc));

        await context.Rates.SetInterestRatesAsync(
            mortgageId,
            new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            [0.06m]);

        return (mortgageId, disbursementId);
    }

    public static async Task<(int MortgageId, int OverpaymentId)> CreateMortgageWithOverpaymentAsync(TestContext context)
    {
        var (mortgageId, _) = await CreatePreparedMortgageAsync(context);

        var paymentDate = new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc);
        await context.Overpayments.AddOverpaymentAsync(mortgageId, paymentDate, 12000m);

        var overpayments = await context.Overpayments.GetOverpaymentsAsync(mortgageId);
        var overpaymentId = overpayments.Single().Id;

        return (mortgageId, overpaymentId);
    }
}
