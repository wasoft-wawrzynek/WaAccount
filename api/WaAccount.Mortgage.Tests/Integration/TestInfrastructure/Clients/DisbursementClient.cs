using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Functions;

namespace WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;

internal sealed class DisbursementClient(DisbursementFunctions functions)
{
    public async Task<List<Disbursement>> GetDisbursementsAsync(int mortgageId)
    {
        var result = await functions.GetDisbursements(HttpRequestFactory.Create(), mortgageId) as OkObjectResult
            ?? throw new InvalidOperationException($"Disbursements for mortgage {mortgageId} were not found.");
        return (List<Disbursement>)result.Value!;
    }

    public async Task SetDisbursementDateAsync(int mortgageId, int disbursementId, DateTime? disbursementDate)
    {
        var request = new SetDisbursementDateRequest { DisbursementDate = disbursementDate };
        await functions.SetDisbursementDate(HttpRequestFactory.CreateJson(request), mortgageId, disbursementId);
    }
}
