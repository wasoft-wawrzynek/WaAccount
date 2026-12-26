using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Database;
using WaAccount.Investments.Dto;

namespace WaAccount.LocalSeed.Seeders;

/// <summary>
/// A small ledger through the module's commands: PLN savings and bonds, a EUR market-valued ETF account and a self-loan.
/// </summary>
public static class InvestmentsSeeder
{
    public sealed record Summary(int Accounts, int Operations);

    public static async Task<Summary> SeedAsync(ISender sender, IServiceProvider services, CancellationToken cancellationToken)
    {
        var savings = await CreateAccountAsync(sender, "Savings account", "Emergency fund", "PLN", AccountKind.CapitalProtected, AccountLiquidity.Instant, cancellationToken);
        var bonds = await CreateAccountAsync(sender, "Treasury bonds", "Inflation-linked bonds", "PLN", AccountKind.CapitalProtected, AccountLiquidity.Delayed, cancellationToken);
        var etf = await CreateAccountAsync(sender, "Global ETF", "Retirement portfolio", "EUR", AccountKind.MarketValued, AccountLiquidity.LockedUntilRetirement, cancellationToken);

        var loanId = await sender.Send(new CreateLoanCommand(SeedUser.Id, SeedUser.Name, SeedUser.IdentityProvider, new CreateLoanRequest { Name = "Car self-loan", Purpose = "Used car bought from savings" }), cancellationToken);
        var loanAccount = await services.GetRequiredService<InvestmentsDbContext>().Loans.Where(loan => loan.Id == loanId).Select(loan => loan.AccountId).SingleAsync(cancellationToken);

        await sender.Send(new CreateExternalFlowCommand(SeedUser.Id, new ExternalFlowOperationRequest { Amount = 60000m, Date = Utc(2024, 1, 15), DestinationAccountId = savings, Notes = "Opening deposit" }), cancellationToken);
        await sender.Send(new CreateTransferCommand(SeedUser.Id, new TransferOperationRequest { Amount = 20000m, Date = Utc(2024, 2, 1), SourceAccountId = savings, DestinationAccountId = bonds }), cancellationToken);
        await sender.Send(new CreateTransferCommand(SeedUser.Id, new TransferOperationRequest { Amount = 17000m, DestinationAmount = 4000m, Date = Utc(2024, 3, 1), SourceAccountId = savings, DestinationAccountId = etf }), cancellationToken);
        await sender.Send(new CreateIncomeCreditCommand(SeedUser.Id, new IncomeCreditOperationRequest { Amount = 1300m, Date = Utc(2024, 12, 31), DestinationAccountId = bonds, Notes = "Bond interest" }), cancellationToken);
        await sender.Send(new CreateTransferCommand(SeedUser.Id, new TransferOperationRequest { Amount = 15000m, Date = Utc(2025, 4, 10), SourceAccountId = savings, DestinationAccountId = loanAccount, Notes = "Car purchase" }), cancellationToken);
        await sender.Send(new CreateMarketValuationAdjustmentCommand(SeedUser.Id, new MarketValuationAdjustmentOperationRequest { CurrentAccountValue = 4650m, Date = Utc(2025, 6, 30), DestinationAccountId = etf }), cancellationToken);
        await sender.Send(new CreateTransferCommand(SeedUser.Id, new TransferOperationRequest { Amount = 5000m, Date = Utc(2025, 10, 10), SourceAccountId = loanAccount, DestinationAccountId = savings, Notes = "Loan repayment" }), cancellationToken);

        return new Summary(Accounts: 4, Operations: 7);
    }

    private static Task<int> CreateAccountAsync(ISender sender, string name, string purpose, string currencyCode, AccountKind kind, AccountLiquidity liquidity, CancellationToken cancellationToken) =>
        sender.Send(new CreateAccountCommand(SeedUser.Id, SeedUser.Name, SeedUser.IdentityProvider, new CreateAccountRequest { Name = name, Purpose = purpose, CurrencyCode = currencyCode, Kind = kind, Liquidity = liquidity }), cancellationToken);

    private static DateTime Utc(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);
}
