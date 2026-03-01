using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Commands;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Tests.TestSupport;

namespace WaAccount.Degiro.Tests;

public class TransactionImportFlowTests
{
    [Fact]
    public async Task Handle_ImportsAllKnownTransactionTypes_AndBuildsExpectedRelations()
    {
        await using var harness = new ImportTestHarness();

        using var csvStream = new CsvImportBuilder()
            .AddRow(TestDates.UtcDate(2026, 7, 1, 10, 0), TestDates.UtcDate(2026, 7, 2), "Acme Corp", "US0000000001", "10 shares purchase @100.00", 1m, "USD", -1000m, "USD", 9000m, "ORD-BUY-1")
            .AddRow(TestDates.UtcDate(2026, 7, 3, 10, 0), TestDates.UtcDate(2026, 7, 4), "Acme Corp", "US0000000001", "5 shares purchase @110.00", 1m, "USD", -550m, "USD", 8450m, "ORD-BUY-2")
            .AddRow(TestDates.UtcDate(2026, 7, 10, 11, 0), TestDates.UtcDate(2026, 7, 11), "Acme Corp", "US0000000001", "12 shares sale @120.00", 1m, "USD", 1440m, "USD", 9890m, "ORD-SELL-1")
            .AddRow(TestDates.UtcDate(2026, 7, 12, 9, 0), TestDates.UtcDate(2026, 7, 12), "Acme Corp", "US0000000001", "Dividend payment", 1m, "USD", 25m, "USD", 9915m, "ORD-DIV-1")
            .AddRow(TestDates.UtcDate(2026, 7, 12, 10, 0), TestDates.UtcDate(2026, 7, 12), "Acme Corp", "US0000000001", "Fee commission", 1m, "USD", -1.20m, "USD", 9913.80m, "ORD-FEE-1")
            .AddRow(TestDates.UtcDate(2026, 7, 13, 8, 0), TestDates.UtcDate(2026, 7, 13), null, null, "Interest income", null, "EUR", 0.50m, "EUR", 1000.50m, "ORD-INT-1")
            .AddRow(TestDates.UtcDate(2026, 7, 13, 9, 0), TestDates.UtcDate(2026, 7, 13), null, null, "FX Credit", 1.23m, "EUR", 200m, "EUR", 1200.50m, "ORD-FX-CR-1")
            .AddRow(TestDates.UtcDate(2026, 7, 13, 9, 1), TestDates.UtcDate(2026, 7, 13), null, null, "FX Withdrawal", 1.23m, "USD", -210m, "USD", 1003m, "ORD-FX-WD-1")
            .AddRow(TestDates.UtcDate(2026, 7, 14, 8, 0), TestDates.UtcDate(2026, 7, 14), null, null, "Transfer from bank", null, "PLN", 1000m, "PLN", 2000m, "ORD-TR-IN-1")
            .AddRow(TestDates.UtcDate(2026, 7, 14, 9, 0), TestDates.UtcDate(2026, 7, 14), null, null, "Transfer to bank", null, "PLN", -300m, "PLN", 1700m, "ORD-TR-OUT-1")
            .AddRow(TestDates.UtcDate(2026, 7, 14, 10, 0), TestDates.UtcDate(2026, 7, 14), null, null, "Cash sweep transfer", null, "PLN", -50m, "PLN", 1650m, "ORD-SWEEP-1")
            .AddRow(TestDates.UtcDate(2026, 7, 15, 10, 0), TestDates.UtcDate(2026, 7, 15), "Acme Corp", "US0000000001", "Konwersja funduszu gotówkowego zakup", null, "EUR", 100m, "EUR", 1100m, "ORD-FUND-BUY-1")
            .AddRow(TestDates.UtcDate(2026, 7, 15, 11, 0), TestDates.UtcDate(2026, 7, 15), "Acme Corp", "US0000000001", "Konwersja funduszu gotówkowego sprzedaż", null, "EUR", -100m, "EUR", 1000m, "ORD-FUND-SELL-1")
            .BuildStream();

        var command = new ImportFromCsvCommand("user-1", "user-1@wa.local", "aad", csvStream);

        var result = await harness.Handler.Handle(command, CancellationToken.None);

        result.Errors.Should().BeEmpty();
        result.Warnings.Should().BeEmpty();
        result.TransactionsImported.Should().Be(13);
        result.PurchaseLotsCreated.Should().Be(2);
        result.LotAllocationsCreated.Should().Be(2);
        result.DuplicatesSkipped.Should().Be(0);

        var transactions = await harness.DbContext.Transactions.AsNoTracking().ToListAsync();
        var positions = await harness.DbContext.Positions.AsNoTracking().ToListAsync();
        var lots = await harness.DbContext.PurchaseLots.AsNoTracking().OrderBy(lot => lot.PurchaseDate).ToListAsync();
        var allocations = await harness.DbContext.LotAllocations.AsNoTracking().OrderBy(allocation => allocation.Id).ToListAsync();

        transactions.Should().HaveCount(13);
        transactions.Count(transaction => transaction.Type == TransactionType.Purchase).Should().Be(2);
        transactions.Count(transaction => transaction.Type == TransactionType.Sale).Should().Be(1);
        transactions.Count(transaction => transaction.Type == TransactionType.Dividend).Should().Be(1);
        transactions.Count(transaction => transaction.Type == TransactionType.Fee).Should().Be(1);
        transactions.Count(transaction => transaction.Type == TransactionType.Interest).Should().Be(1);
        transactions.Count(transaction => transaction.Type == TransactionType.FxCredit).Should().Be(1);
        transactions.Count(transaction => transaction.Type == TransactionType.FxWithdrawal).Should().Be(1);
        transactions.Count(transaction => transaction.Type == TransactionType.DepositTransfer).Should().Be(1);
        transactions.Count(transaction => transaction.Type == TransactionType.WithdrawalTransfer).Should().Be(1);
        transactions.Count(transaction => transaction.Type == TransactionType.Sweep).Should().Be(1);
        transactions.Count(transaction => transaction.Type == TransactionType.FundConversionBuy).Should().Be(1);
        transactions.Count(transaction => transaction.Type == TransactionType.FundConversionSell).Should().Be(1);

        lots.Should().HaveCount(2);
        lots[0].QuantityPurchased.Should().Be(10m);
        lots[0].QuantityRemaining.Should().Be(0m);
        lots[0].ExchangeRateId.Should().NotBeNull();
        lots[1].QuantityPurchased.Should().Be(5m);
        lots[1].QuantityRemaining.Should().Be(3m);
        lots[1].ExchangeRateId.Should().NotBeNull();

        allocations.Should().HaveCount(2);
        allocations[0].QuantitySold.Should().Be(10m);
        allocations[1].QuantitySold.Should().Be(2m);
        allocations.Should().OnlyContain(allocation => allocation.SaleExchangeRateId.HasValue);
        allocations.Should().OnlyContain(allocation => allocation.PurchaseExchangeRateId.HasValue);

        positions.Should().ContainSingle();
        var position = positions.Single();
        position.Quantity.Should().Be(3m);
        position.AverageCostPrice.Should().BeApproximately(103.3333333333m, 0.0000001m);

        var rateTypes = new[] { TransactionType.Purchase, TransactionType.Sale, TransactionType.Dividend, TransactionType.Fee };
        transactions.Where(transaction => rateTypes.Contains(transaction.Type))
            .Should().OnlyContain(transaction => transaction.ExchangeRateId.HasValue);

        var noRateTypes = new[]
        {
            TransactionType.Interest,
            TransactionType.FxCredit,
            TransactionType.FxWithdrawal,
            TransactionType.DepositTransfer,
            TransactionType.WithdrawalTransfer,
            TransactionType.Sweep,
            TransactionType.FundConversionBuy,
            TransactionType.FundConversionSell
        };

        transactions.Where(transaction => noRateTypes.Contains(transaction.Type))
            .Should().OnlyContain(transaction => !transaction.ExchangeRateId.HasValue);

        transactions.Single(transaction => transaction.Type == TransactionType.FxCredit).FxRate.Should().Be(1.23m);
        transactions.Single(transaction => transaction.Type == TransactionType.FxWithdrawal).FxRate.Should().Be(1.23m);

        var users = await harness.DbContext.Users.AsNoTracking().ToListAsync();
        users.Should().ContainSingle(user => user.Id == "user-1" && user.Email == "user-1@wa.local" && user.IdentityProvider == "aad");
    }

    [Fact]
    public async Task Handle_WhenImportingSameFileTwice_SkipsDuplicates()
    {
        await using var harness = new ImportTestHarness();

        var csvBuilder = new CsvImportBuilder()
            .AddRow(TestDates.UtcDate(2026, 8, 1, 10, 0), TestDates.UtcDate(2026, 8, 2), "Acme Corp", "US0000000001", "10 shares purchase @100.00", 1m, "USD", -1000m, "USD", 9000m, "ORD-DUP-1")
            .AddRow(TestDates.UtcDate(2026, 8, 2, 10, 0), TestDates.UtcDate(2026, 8, 3), "Acme Corp", "US0000000001", "5 shares sale @110.00", 1m, "USD", 550m, "USD", 9550m, "ORD-DUP-2")
            .AddRow(TestDates.UtcDate(2026, 8, 2, 11, 0), TestDates.UtcDate(2026, 8, 3), null, null, "Transfer from bank", null, "PLN", 200m, "PLN", 1200m, "ORD-DUP-3");

        ImportFromCsvCommand BuildCommand()
        {
            return new ImportFromCsvCommand("user-2", "user-2@wa.local", "aad", csvBuilder.BuildStream());
        }

        var firstResult = await harness.Handler.Handle(BuildCommand(), CancellationToken.None);
        var secondResult = await harness.Handler.Handle(BuildCommand(), CancellationToken.None);

        firstResult.Errors.Should().BeEmpty();
        secondResult.Errors.Should().BeEmpty();

        firstResult.TransactionsImported.Should().Be(3);
        firstResult.DuplicatesSkipped.Should().Be(0);

        secondResult.TransactionsImported.Should().Be(0);
        secondResult.DuplicatesSkipped.Should().Be(csvBuilder.RowCount);

        var transactions = await harness.DbContext.Transactions.AsNoTracking().Where(transaction => transaction.UserId == "user-2").ToListAsync();
        transactions.Should().HaveCount(3);
    }
}
