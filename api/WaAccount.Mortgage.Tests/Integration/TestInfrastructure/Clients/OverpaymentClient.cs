using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

internal sealed class OverpaymentClient(OverpaymentFunctions functions)
{
    public async Task<List<Overpayment>> GetOverpaymentsAsync(int mortgageId)
    {
        var result = await functions.GetOverpayments(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Overpayments for mortgage {mortgageId} were not found.");
        return (List<Overpayment>)result.Value!;
    }

    public async Task AddOverpaymentAsync(int mortgageId, DateTime paymentDate, decimal amount)
    {
        var request = new AddOverpaymentRequest { Amount = amount, PaymentDate = paymentDate };
        await functions.AddOverpayment(HttpRequestFactory.CreateJson(request), mortgageId);
    }

    public async Task UpdateOverpaymentAsync(int mortgageId, int overpaymentId, DateTime paymentDate, decimal amount)
    {
        var request = new UpdateOverpaymentRequest { Amount = amount, PaymentDate = paymentDate };
        await functions.UpdateOverpayment(HttpRequestFactory.CreateJson(request), mortgageId, overpaymentId);
    }

    public async Task DeleteOverpaymentAsync(int mortgageId, int overpaymentId)
    {
        await functions.DeleteOverpayment(HttpRequestFactory.Create(), mortgageId, overpaymentId);
    }

    public async Task<OverpaymentStats> GetOverpaymentStatsAsync(int mortgageId)
    {
        var result = await functions.GetOverpaymentStats(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Overpayment stats for mortgage {mortgageId} were not found.");
        return (OverpaymentStats)result.Value!;
    }
}
