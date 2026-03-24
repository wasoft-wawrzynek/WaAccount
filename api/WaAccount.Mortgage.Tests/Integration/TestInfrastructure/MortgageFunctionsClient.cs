using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using WaAccount.Mortgage.Functions;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

internal sealed class MortgageFunctionsClient(MortgageFunctions functions)
{
    public async Task<int> CreateMortgageAsync(CreateMortgageRequest request)
    {
        var result = (ObjectResult)await functions.CreateMortgage(HttpRequestFactory.CreateJson(request));
        var element = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(result.Value));
        return element.GetProperty("id").GetInt32();
    }

    public async Task<List<MortgageListItem>> GetMortgagesAsync()
    {
        var result = (OkObjectResult)await functions.GetMortgages(HttpRequestFactory.Create());
        return (List<MortgageListItem>)result.Value!;
    }

    public async Task<List<Disbursement>> GetDisbursementsAsync(int mortgageId)
    {
        var result = await functions.GetDisbursements(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Disbursements for mortgage {mortgageId} were not found.");
        return (List<Disbursement>)result.Value!;
    }

    public async Task<List<Overpayment>> GetOverpaymentsAsync(int mortgageId)
    {
        var result = await functions.GetOverpayments(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Overpayments for mortgage {mortgageId} were not found.");
        return (List<Overpayment>)result.Value!;
    }

    public async Task<RateChangesResult> GetRateChangesAsync(int mortgageId)
    {
        var result = await functions.GetRateChanges(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Rate changes for mortgage {mortgageId} were not found.");
        return (RateChangesResult)result.Value!;
    }

    public async Task<MortgageTimeline> GetMortgageTimelineAsync(int mortgageId)
    {
        var result = await functions.GetMortgageTimeline(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Timeline for mortgage {mortgageId} was not found.");
        return (MortgageTimeline)result.Value!;
    }

    public async Task<MortgageStats> GetMortgageStatsAsync(int mortgageId)
    {
        var result = await functions.GetMortgageStats(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Stats for mortgage {mortgageId} were not found.");
        return (MortgageStats)result.Value!;
    }

    public async Task SetDisbursementDateAsync(int mortgageId, int disbursementId, DateTime? disbursementDate)
    {
        var request = new SetDisbursementDateRequest { DisbursementDate = disbursementDate };
        await functions.SetDisbursementDate(HttpRequestFactory.CreateJson(request), mortgageId, disbursementId);
    }

    public async Task SetInterestRatesAsync(int mortgageId, DateTime? firstRateDate, IReadOnlyList<decimal> rates)
    {
        var request = new SetInterestRatesRequest { FirstRateDate = firstRateDate, Rates = rates.ToList() };
        await functions.SetInterestRates(HttpRequestFactory.CreateJson(request), mortgageId);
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

    public async Task<int> CreateScenarioAsync(int mortgageId, string name, List<int> trancheIds, List<int> overpaymentIds)
    {
        var request = new CreateScenarioRequest { Name = name, TrancheIds = trancheIds, OverpaymentIds = overpaymentIds };
        var result = (ObjectResult)await functions.CreateScenario(HttpRequestFactory.CreateJson(request), mortgageId);
        var element = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(result.Value));
        return element.GetProperty("id").GetInt32();
    }

    public async Task<List<MortgageScenarioDto>> GetScenariosAsync(int mortgageId)
    {
        var result = await functions.GetScenarios(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Scenarios for mortgage {mortgageId} were not found.");
        return (List<MortgageScenarioDto>)result.Value!;
    }

    public async Task UpdateScenarioAsync(int mortgageId, int scenarioId, string name, List<int> trancheIds, List<int> overpaymentIds)
    {
        var request = new UpdateScenarioRequest { Name = name, TrancheIds = trancheIds, OverpaymentIds = overpaymentIds };
        await functions.UpdateScenario(HttpRequestFactory.CreateJson(request), mortgageId, scenarioId);
    }

    public async Task DeleteScenarioAsync(int mortgageId, int scenarioId)
    {
        await functions.DeleteScenario(HttpRequestFactory.Create(), mortgageId, scenarioId);
    }

    public async Task<ComparisonTimeline> GetComparisonTimelineAsync(int mortgageId, int scenarioId)
    {
        var result = await functions.GetComparisonTimeline(HttpRequestFactory.Create(), mortgageId, scenarioId) as OkObjectResult
            ?? throw new InvalidOperationException($"Comparison for mortgage {mortgageId}, scenario {scenarioId} was not found.");
        return (ComparisonTimeline)result.Value!;
    }
}
