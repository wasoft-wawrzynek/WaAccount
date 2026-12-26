using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Mortgage.Commands;
using WaAccount.Mortgage.Database;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Dto;

namespace WaAccount.LocalSeed.Seeders;

/// <summary>
/// One mortgage in two tranches with WIBOR changes and overpayments, plus an alternative scenario. Installments come from the module's own projection.
/// </summary>
public static class MortgageSeeder
{
    public static async Task<int> SeedAsync(ISender sender, IServiceProvider services, CancellationToken cancellationToken)
    {
        var mortgageId = await sender.Send(new CreateMortgageCommand(SeedUser.Id, SeedUser.IdentityProvider, new CreateMortgageRequest
        {
            Name = "Flat on Example Street",
            TotalInstallments = 300,
            GracePeriodMonths = 0,
            WiborFrequency = WiborFrequency.Wibor6M,
            BankMargin = 0.0199m,
            InstallmentDay = 5,
            Disbursements = [new CreateMortgageDisbursement { Amount = 350000m }, new CreateMortgageDisbursement { Amount = 150000m }]
        }), cancellationToken);

        var disbursementIds = await services.GetRequiredService<MortgageDbContext>().Disbursements
            .Where(disbursement => disbursement.MortgageId == mortgageId)
            .OrderBy(disbursement => disbursement.Id)
            .Select(disbursement => disbursement.Id)
            .ToListAsync(cancellationToken);

        await sender.Send(new SetDisbursementDateCommand(mortgageId, SeedUser.Id, disbursementIds[0], new SetDisbursementDateRequest { DisbursementDate = Utc(2022, 3, 10) }), cancellationToken);
        await sender.Send(new SetDisbursementDateCommand(mortgageId, SeedUser.Id, disbursementIds[1], new SetDisbursementDateRequest { DisbursementDate = Utc(2022, 9, 12) }), cancellationToken);
        await sender.Send(new SetInterestRatesCommand(mortgageId, SeedUser.Id, new SetInterestRatesRequest { FirstRateDate = Utc(2022, 3, 10), Rates = [0.0465m, 0.0727m, 0.0690m, 0.0581m, 0.0585m, 0.0571m, 0.0489m, 0.0452m, 0.0438m] }), cancellationToken);
        await sender.Send(new AddOverpaymentCommand(mortgageId, SeedUser.Id, new AddOverpaymentRequest { Amount = 20000m, PaymentDate = Utc(2024, 6, 20) }), cancellationToken);
        await sender.Send(new AddOverpaymentCommand(mortgageId, SeedUser.Id, new AddOverpaymentRequest { Amount = 15000m, PaymentDate = Utc(2025, 11, 14) }), cancellationToken);

        await sender.Send(new CreateScenarioCommand(mortgageId, SeedUser.Id, new CreateScenarioRequest { Name = "Without overpayments", DisbursementIds = disbursementIds }), cancellationToken);

        return mortgageId;
    }

    private static DateTime Utc(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);
}
