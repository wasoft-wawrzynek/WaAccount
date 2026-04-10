using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class SetInterestRatesEndpointTests
{

    [Fact]
    public async Task SetInterestRates_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        var otherUserContext = factory.CreateContext("another-user");
        var functions = otherUserContext.Rates.Functions;

        var request = HttpRequestFactory.CreateJson(new SetInterestRatesRequest
        {
            FirstRateDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Rates = [0.06m]
        });

        var result = await FunctionResultHelper.InvokeAsync(() => functions.SetInterestRates(request, mortgageId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task SetInterestRates_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        var functions = ownerContext.Rates.Functions;

        var result = await FunctionResultHelper.InvokeAsync(() => functions.SetInterestRates(HttpRequestFactory.CreateEmptyJson(), mortgageId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task SetInterestRates_WhenFirstRateDateIsMissingForInitialSetup_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        var functions = ownerContext.Rates.Functions;

        var request = HttpRequestFactory.CreateJson(new SetInterestRatesRequest
        {
            FirstRateDate = null,
            Rates = [0.06m]
        });

        var result = await FunctionResultHelper.InvokeAsync(() => functions.SetInterestRates(request, mortgageId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("First rate date is required when no rates have been set yet.");
    }

    [Fact]
    public async Task SetInterestRates_WithValidRequest_StoresRateChanges()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var rateClient = ownerContext.Rates;

        await rateClient.SetInterestRatesAsync(mortgageId, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), [0.055m, 0.0525m]);

        var rateChangesResult = await rateClient.GetRateChangesAsync(mortgageId);
        rateChangesResult.RateChanges.Should().HaveCount(2);
        rateChangesResult.RateChanges[0].NewWiborRate.Should().Be(0.055m);
        rateChangesResult.RateChanges[0].EffectiveDate.Should().Be(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task SetInterestRates_WithAlternativeScenarios_RecalculatesAllScenarioSchedules()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var rateClient = ownerContext.Rates;
        var disbursementClient = ownerContext.Disbursements;
        var scenarioClient = ownerContext.Scenarios;

        var (mortgageId, disbursementId) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);

        var disbursements = await disbursementClient.GetDisbursementsAsync(mortgageId);
        var allDisbursementIds = disbursements.Select(d => d.Id).ToList();

        var scenario1Id = await scenarioClient.CreateScenarioAsync(mortgageId, new CreateScenarioRequest
        {
            Name = "Scenario A",
            DisbursementIds = allDisbursementIds,
            OverpaymentIds = []
        });

        var scenario2Id = await scenarioClient.CreateScenarioAsync(mortgageId, new CreateScenarioRequest
        {
            Name = "Scenario B",
            DisbursementIds = allDisbursementIds,
            OverpaymentIds = []
        });

        var comparisonBefore1 = await scenarioClient.GetScenarioComparisonAsync(mortgageId, scenario1Id);
        var comparisonBefore2 = await scenarioClient.GetScenarioComparisonAsync(mortgageId, scenario2Id);

        var initialRate = comparisonBefore1.Rows.First().AltInstallmentAmount;
        initialRate.Should().NotBeNull();

        var newFirstRateDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await rateClient.SetInterestRatesAsync(mortgageId, newFirstRateDate, [0.03m]);

        var comparisonAfter1 = await scenarioClient.GetScenarioComparisonAsync(mortgageId, scenario1Id);
        var comparisonAfter2 = await scenarioClient.GetScenarioComparisonAsync(mortgageId, scenario2Id);

        comparisonAfter1.Rows.Should().NotBeEmpty();
        comparisonAfter2.Rows.Should().NotBeEmpty();

        var updatedRate1 = comparisonAfter1.Rows.First(r => !r.MainInstallmentAmount.HasValue || r.MainInstallmentAmount > 0).AltInstallmentAmount;
        var updatedRate2 = comparisonAfter2.Rows.First(r => !r.MainInstallmentAmount.HasValue || r.MainInstallmentAmount > 0).AltInstallmentAmount;

        updatedRate1.Should().NotBe(initialRate, "scenario A installments should change after rate update");
        updatedRate2.Should().NotBe(initialRate, "scenario B installments should change after rate update");

        var mainInstallment = comparisonAfter1.Rows.First(r => r.MainInstallmentAmount.HasValue && r.MainInstallmentAmount > 0).MainInstallmentAmount;
        updatedRate1.Should().Be(mainInstallment, "scenario A should match main scenario installment for same disbursements and rate");
        updatedRate2.Should().Be(mainInstallment, "scenario B should match main scenario installment for same disbursements and rate");
    }
}

