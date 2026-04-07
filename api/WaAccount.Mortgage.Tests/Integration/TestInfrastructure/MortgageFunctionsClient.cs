using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using WaAccount.Mortgage.Functions;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

internal sealed class MortgageFunctionsClient(MortgageFunctions functions)
{
    public async Task<int> CreateMortgageAsync(CreateMortgageRequest request)
    {
        var result = await functions.CreateMortgage(HttpRequestFactory.CreateJson(request)) as ObjectResult
            ?? throw new InvalidOperationException("CreateMortgage did not return an object payload.");

        if (result.StatusCode != StatusCodes.Status201Created)
        {
            throw new InvalidOperationException($"CreateMortgage returned unexpected status code '{result.StatusCode?.ToString() ?? "null"}'.");
        }

        return (int)result.Value!;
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

    public async Task<OverpaymentStats> GetOverpaymentStatsAsync(int mortgageId)
    {
        var result = await functions.GetOverpaymentStats(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Overpayment stats for mortgage {mortgageId} were not found.");
        return (OverpaymentStats)result.Value!;
    }

    public async Task<ProjectedScheduleResult> GetProjectedScheduleAsync(int mortgageId, decimal monthlyPayment)
    {
        var request = new ProjectedScheduleRequest(monthlyPayment);
        var result = await functions.GetProjectedSchedule(HttpRequestFactory.CreateJson(request), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Projected schedule for mortgage {mortgageId} was not found.");
        return (ProjectedScheduleResult)result.Value!;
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

    public async Task<int> CreateScenarioAsync(int mortgageId, CreateScenarioRequest request)
    {
        var result = await functions.CreateScenario(HttpRequestFactory.CreateJson(request), mortgageId) as ObjectResult
            ?? throw new InvalidOperationException("CreateScenario did not return an object payload.");

        if (result.StatusCode != StatusCodes.Status201Created)
        {
            throw new InvalidOperationException($"CreateScenario returned unexpected status code '{result.StatusCode?.ToString() ?? "null"}'.");
        }

        return (int)result.Value!;
    }

    public async Task<ScenarioComparison> GetScenarioComparisonAsync(int mortgageId, int scenarioId)
    {
        var result = await functions.GetScenarioComparison(HttpRequestFactory.Create(), mortgageId, scenarioId) as OkObjectResult
            ?? throw new InvalidOperationException($"Scenario comparison for mortgage {mortgageId} scenario {scenarioId} was not found.");
        return (ScenarioComparison)result.Value!;
    }

}
