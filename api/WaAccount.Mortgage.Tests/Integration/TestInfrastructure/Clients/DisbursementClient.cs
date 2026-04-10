using MediatR;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

internal sealed class DisbursementClient(UserContext userContext, ISender sender)
{
    public DisbursementFunctions Functions { get; } = new(userContext, sender);

    public async Task<List<Disbursement>> GetDisbursementsAsync(int mortgageId)
    {
        var result = await Functions.GetDisbursements(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Disbursements for mortgage {mortgageId} were not found.");
        return (List<Disbursement>)result.Value!;
    }

    public async Task SetDisbursementDateAsync(int mortgageId, int disbursementId, DateTime? disbursementDate)
    {
        var request = new SetDisbursementDateRequest { DisbursementDate = disbursementDate };
        await Functions.SetDisbursementDate(HttpRequestFactory.CreateJson(request), mortgageId, disbursementId);
    }
}
