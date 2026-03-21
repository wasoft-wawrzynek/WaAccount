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

    public async Task<MortgageSchedule> GetMortgageScheduleAsync(int mortgageId)
    {
        return await sender.Send(new GetMortgageScheduleQuery(mortgageId, userId))
            ?? throw new InvalidOperationException($"Mortgage schedule for {mortgageId} was not found.");
    }

    public Task RecordDisbursementAsync(int mortgageId, int disbursementId, DateTime disbursementDate)
    {
        var request = new SetDisbursementDateRequest
        {
            DisbursementDate = disbursementDate
        };

        return sender.Send(new SetDisbursementDateCommand(mortgageId, userId, disbursementId, request));
    }

    public Task SetInterestRatesAsync(int mortgageId, DateTime? firstRateDate, IReadOnlyList<decimal> rates)
    {
        var request = new SetInterestRatesRequest
        {
            FirstRateDate = firstRateDate,
            Rates = rates.ToList()
        };

        return sender.Send(new SetInterestRatesCommand(mortgageId, userId, request));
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

    public Task UpdateOverpaymentAsync(int mortgageId, int overpaymentId, DateTime paymentDate, decimal amount)
    {
        var request = new UpdateOverpaymentRequest
        {
            PaymentDate = paymentDate,
            Amount = amount
        };

        return sender.Send(new UpdateOverpaymentCommand(mortgageId, userId, overpaymentId, request));
    }

    public Task DeleteOverpaymentAsync(int mortgageId, int overpaymentId)
    {
        return sender.Send(new DeleteOverpaymentCommand(mortgageId, userId, overpaymentId));
    }

    public Task SetDisbursementDateAsync(int mortgageId, int disbursementId, DateTime disbursementDate)
    {
        var request = new SetDisbursementDateRequest
        {
            DisbursementDate = disbursementDate
        };

        return sender.Send(new SetDisbursementDateCommand(mortgageId, userId, disbursementId, request));
    }

    public Task ClearDisbursementDateAsync(int mortgageId, int disbursementId)
    {
        var request = new SetDisbursementDateRequest
        {
            DisbursementDate = null
        };

        return sender.Send(new SetDisbursementDateCommand(mortgageId, userId, disbursementId, request));
    }
}
