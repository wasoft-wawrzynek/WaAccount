using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration.Endpoints;

public class AdminEndpointTests
{
    #region GetAllUsers

    [Fact]
    public async Task GetAllUsers_WhenUserIsNotAdmin_ReturnsForbidden()
    {
        await using var factory = TestContextFactory.Create();
        var userContext = factory.CreateContext("regular-user");

        var result = await FunctionResultHelper.InvokeAsync(() =>
            userContext.Admin.Functions.GetAllUsers(HttpRequestFactory.Create()));

        result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task GetAllUsers_WithOnlyAdminUser_ReturnsSingleEntry()
    {
        await using var factory = TestContextFactory.Create();
        var adminContext = factory.CreateAdminContext("admin-user");

        var result = await adminContext.Admin.GetAllUsersAsync();

        result.Items.Should().ContainSingle().Which.UserId.Should().Be("admin-user");
        result.TotalCount.Should().Be(1);
        result.HasMore.Should().BeFalse();
    }

    [Fact]
    public async Task GetAllUsers_ReturnsAllRegisteredUsers()
    {
        await using var factory = TestContextFactory.Create();
        factory.CreateContext("user-a");
        factory.CreateContext("user-b");
        var adminContext = factory.CreateAdminContext("admin-user");

        var result = await adminContext.Admin.GetAllUsersAsync();

        // user-a, user-b, admin-user
        result.TotalCount.Should().Be(3);
        result.Items.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetAllUsers_WithTakeLimit_ReturnsPaginatedSlice()
    {
        await using var factory = TestContextFactory.Create();
        factory.CreateContext("user-a");
        factory.CreateContext("user-b");
        factory.CreateContext("user-c");
        var adminContext = factory.CreateAdminContext("admin-user");

        var result = await adminContext.Admin.GetAllUsersAsync(skip: 0, take: 2);

        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(4); // user-a, user-b, user-c, admin-user
        result.HasMore.Should().BeTrue();
    }

    [Fact]
    public async Task GetAllUsers_WithSkip_ReturnsCorrectPage()
    {
        await using var factory = TestContextFactory.Create();
        factory.CreateContext("user-a");
        factory.CreateContext("user-b");
        factory.CreateContext("user-c");
        var adminContext = factory.CreateAdminContext("admin-user");

        var firstPage = await adminContext.Admin.GetAllUsersAsync(skip: 0, take: 2);
        var secondPage = await adminContext.Admin.GetAllUsersAsync(skip: 2, take: 2);

        firstPage.Items.Should().HaveCount(2);
        secondPage.Items.Should().HaveCount(2);
        firstPage.Items.Select(u => u.UserId).Should().NotIntersectWith(secondPage.Items.Select(u => u.UserId));
    }

    [Fact]
    public async Task GetAllUsers_WithFilter_ReturnsOnlyMatchingUsers()
    {
        await using var factory = TestContextFactory.Create();
        factory.CreateContext("alice");
        factory.CreateContext("bob");
        var adminContext = factory.CreateAdminContext("admin-user");

        var result = await adminContext.Admin.GetAllUsersAsync(filter: "alice");

        result.Items.Should().ContainSingle();
        result.Items[0].DisplayName.Should().Contain("alice");
        result.TotalCount.Should().Be(1);
        result.HasMore.Should().BeFalse();
    }

    [Fact]
    public async Task GetAllUsers_FilterWithNoMatch_ReturnsEmptyResult()
    {
        await using var factory = TestContextFactory.Create();
        factory.CreateContext("alice");
        var adminContext = factory.CreateAdminContext("admin-user");

        var result = await adminContext.Admin.GetAllUsersAsync(filter: "nonexistent");

        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
    }

    #endregion

    #region GetUserMortgages

    [Fact]
    public async Task GetUserMortgages_WhenUserIsNotAdmin_ReturnsForbidden()
    {
        await using var factory = TestContextFactory.Create();
        var userContext = factory.CreateContext("regular-user");

        var result = await FunctionResultHelper.InvokeAsync(() =>
            userContext.Admin.Functions.GetUserMortgages(HttpRequestFactory.Create(), "regular-user"));

        result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task GetUserMortgages_WhenUserHasNoMortgages_ReturnsEmptyList()
    {
        await using var factory = TestContextFactory.Create();
        factory.CreateContext("owner-user");
        var adminContext = factory.CreateAdminContext("admin-user");

        var result = await adminContext.Admin.GetUserMortgagesAsync("owner-user");

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetUserMortgages_OwnerHasIsOwnerFlag()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var adminContext = factory.CreateAdminContext("admin-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);

        var result = await adminContext.Admin.GetUserMortgagesAsync("owner-user");

        result.Should().ContainSingle().Which.IsOwner.Should().BeTrue();
        result.Single().MortgageId.Should().Be(mortgageId);
    }

    [Fact]
    public async Task GetUserMortgages_SharedUserHasIsAssignedFlag()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        factory.CreateContext("shared-user");
        var adminContext = factory.CreateAdminContext("admin-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        await ownerContext.Mortgages.ShareMortgageAsync(mortgageId, new ShareMortgageRequest { UserId = "shared-user" });

        var result = await adminContext.Admin.GetUserMortgagesAsync("shared-user");

        result.Should().ContainSingle().Which.IsAssigned.Should().BeTrue();
        result.Single().IsOwner.Should().BeFalse();
    }

    #endregion

    #region AssignMortgage

    [Fact]
    public async Task AssignMortgage_WhenUserIsNotAdmin_ReturnsForbidden()
    {
        await using var factory = TestContextFactory.Create();
        var userContext = factory.CreateContext("regular-user");

        var result = await FunctionResultHelper.InvokeAsync(() =>
            userContext.Admin.Functions.AssignMortgage(HttpRequestFactory.Create(), "regular-user", 1));

        result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task AssignMortgage_WhenAdminAssignsMortgageToUser_ReturnsNoContent()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        factory.CreateContext("target-user");
        var adminContext = factory.CreateAdminContext("admin-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);

        var result = await FunctionResultHelper.InvokeAsync(() =>
            adminContext.Admin.Functions.AssignMortgage(HttpRequestFactory.Create(), "target-user", mortgageId));

        result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task AssignMortgage_AfterAssignment_UserSeesTheMortgage()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        factory.CreateContext("target-user");
        var adminContext = factory.CreateAdminContext("admin-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        await FunctionResultHelper.InvokeAsync(() =>
            adminContext.Admin.Functions.AssignMortgage(HttpRequestFactory.Create(), "target-user", mortgageId));

        var mortgages = await adminContext.Admin.GetUserMortgagesAsync("target-user");
        mortgages.Should().ContainSingle(m => m.MortgageId == mortgageId && m.IsAssigned);
    }

    #endregion

    #region UnassignMortgage

    [Fact]
    public async Task UnassignMortgage_WhenUserIsNotAdmin_ReturnsForbidden()
    {
        await using var factory = TestContextFactory.Create();
        var userContext = factory.CreateContext("regular-user");

        var result = await FunctionResultHelper.InvokeAsync(() =>
            userContext.Admin.Functions.UnassignMortgage(HttpRequestFactory.Create(), "regular-user", 1));

        result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task UnassignMortgage_WhenAdminRemovesAccess_ReturnsNoContent()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        factory.CreateContext("shared-user");
        var adminContext = factory.CreateAdminContext("admin-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        await ownerContext.Mortgages.ShareMortgageAsync(mortgageId, new ShareMortgageRequest { UserId = "shared-user" });

        var result = await FunctionResultHelper.InvokeAsync(() =>
            adminContext.Admin.Functions.UnassignMortgage(HttpRequestFactory.Create(), "shared-user", mortgageId));

        result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task UnassignMortgage_AfterRemoval_UserLosesAccessToMortgage()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        factory.CreateContext("shared-user");
        var adminContext = factory.CreateAdminContext("admin-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        await ownerContext.Mortgages.ShareMortgageAsync(mortgageId, new ShareMortgageRequest { UserId = "shared-user" });
        await FunctionResultHelper.InvokeAsync(() =>
            adminContext.Admin.Functions.UnassignMortgage(HttpRequestFactory.Create(), "shared-user", mortgageId));

        var mortgages = await adminContext.Admin.GetUserMortgagesAsync("shared-user");
        mortgages.Should().NotContain(m => m.MortgageId == mortgageId && m.IsAssigned);
    }

    #endregion
}
