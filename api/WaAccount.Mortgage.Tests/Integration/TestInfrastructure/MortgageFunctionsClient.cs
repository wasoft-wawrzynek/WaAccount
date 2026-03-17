using MediatR;
using WaAccount.Mortgage.Commands;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Queries;

namespace WaAccount.Mortgage.Tests.Integration;

internal sealed class MortgageFunctionsClient(ISender sender, string userId)
{
    public Task<int> CreateMortgageAsync(CreateMortgageRequest request)
    {
        return sender.Send(new CreateMortgageCommand(userId, request));
    }

    public async Task<MortgageScheduleDto> GetMortgageScheduleAsync(int mortgageId)
    {
        return await sender.Send(new GetMortgageScheduleQuery(mortgageId, userId))
            ?? throw new InvalidOperationException($"Mortgage schedule for {mortgageId} was not found.");
    }

    public Task RecordTrancheDisbursementAsync(int mortgageId, int trancheId, DateTime disbursementDate)
    {
        var request = new RecordTrancheDisbursementRequest
        {
            TrancheId = trancheId,
            DisbursementDate = disbursementDate
        };

        return sender.Send(new RecordTrancheDisbursementCommand(mortgageId, userId, request));
    }

    public Task AddInterestRateChangeAsync(int mortgageId, decimal newWiborRate)
    {
        var request = new AddInterestRateChangeRequest
        {
            NewWiborRate = newWiborRate
        };

        return sender.Send(new AddInterestRateChangeCommand(mortgageId, userId, request));
    }

    public Task AddOverpaymentAsync(int mortgageId, DateTime paymentDate, decimal amount)
    {
        var request = new AddOverpaymentRequest
        {
            PaymentDate = paymentDate,
            Amount = amount
        };

        return sender.Send(new AddOverpaymentCommand(mortgageId, userId, request));
    }
}
