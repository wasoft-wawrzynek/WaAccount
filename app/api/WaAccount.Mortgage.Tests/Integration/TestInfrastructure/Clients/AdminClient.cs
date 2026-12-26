using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

internal sealed class AdminClient(UserContext userContext, ISender sender, IUserRepository userRepository)
{
    public AdminFunctions Functions { get; } = new(NullLogger<AdminFunctions>.Instance, userContext, sender, userRepository);

    public async Task<PagedResult<AdminUserListItem>> GetAllUsersAsync(string? filter = null, int skip = 0, int take = 20)
    {
        var queryParams = new Dictionary<string, string?> { ["skip"] = skip.ToString(), ["take"] = take.ToString() };
        if (filter is not null)
            queryParams["filter"] = filter;

        var result = (OkObjectResult)await Functions.GetAllUsers(HttpRequestFactory.CreateWithQueryString(queryParams));
        return (PagedResult<AdminUserListItem>)result.Value!;
    }

    public async Task<List<UserMortgageItem>> GetUserMortgagesAsync(string userId, string? filter = null)
    {
        var queryParams = new Dictionary<string, string?>();
        if (filter is not null)
            queryParams["filter"] = filter;

        var request = queryParams.Count > 0
            ? HttpRequestFactory.CreateWithQueryString(queryParams)
            : HttpRequestFactory.Create();

        var result = (OkObjectResult)await Functions.GetUserMortgages(request, userId);
        return (List<UserMortgageItem>)result.Value!;
    }
}
