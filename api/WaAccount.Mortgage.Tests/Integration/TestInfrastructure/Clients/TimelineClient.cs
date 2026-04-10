using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

internal sealed class TimelineClient(TimelineFunctions functions)
{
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

    public async Task<ProjectedScheduleResult> GetProjectedScheduleAsync(int mortgageId, decimal monthlyPayment)
    {
        var request = new ProjectedScheduleRequest(monthlyPayment);
        var result = await functions.GetProjectedSchedule(HttpRequestFactory.CreateJson(request), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Projected schedule for mortgage {mortgageId} was not found.");
        return (ProjectedScheduleResult)result.Value!;
    }
}
