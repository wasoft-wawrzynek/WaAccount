using MediatR;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

internal sealed class TimelineClient(UserContext userContext, ISender sender)
{
    public TimelineFunctions Functions { get; } = new(userContext, sender);

    public async Task<MortgageTimeline> GetMortgageTimelineAsync(int mortgageId)
    {
        var result = await Functions.GetMortgageTimeline(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Timeline for mortgage {mortgageId} was not found.");
        return (MortgageTimeline)result.Value!;
    }

    public async Task<MortgageStats> GetMortgageStatsAsync(int mortgageId)
    {
        var result = await Functions.GetMortgageStats(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Stats for mortgage {mortgageId} were not found.");
        return (MortgageStats)result.Value!;
    }

    public async Task<ProjectedScheduleResult> GetProjectedScheduleAsync(int mortgageId, decimal monthlyPayment)
    {
        var request = new ProjectedScheduleRequest(monthlyPayment);
        var result = await Functions.GetProjectedSchedule(HttpRequestFactory.CreateJson(request), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Projected schedule for mortgage {mortgageId} was not found.");
        return (ProjectedScheduleResult)result.Value!;
    }
}
