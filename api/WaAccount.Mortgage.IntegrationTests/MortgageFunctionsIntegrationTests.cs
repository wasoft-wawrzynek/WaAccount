using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace WaAccount.Mortgage.IntegrationTests;

public class MortgageFunctionsIntegrationTests
{
    [Fact]
    public async Task GetMortgages_ReturnsSuccessStatusCode()
    {
        await using var testContext = TestContext.Create();

        var result = await testContext.MortgageFunctions.GetMortgages(testContext.CreateHttpRequest());

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
    }
}
