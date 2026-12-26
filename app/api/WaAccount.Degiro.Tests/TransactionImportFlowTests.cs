using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Commands;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Queries;
using WaAccount.Degiro.Tests.TestSupport;

namespace WaAccount.Degiro.Tests;

public class TransactionImportFlowTests
{
    [Fact]
    public async Task Handle_WhenSameSaleIsImportedFromDifferentCsvFormats_SkipsDuplicate()
    {
        await using var harness = new ImportTestHarness();

        const string header = "Data,Czas,Data,Produkt,ISIN,Opis,Kurs,Zmiana,,Saldo,,Identyfikator zlecenia";
        const string oldFormatPurchaseRow = "27-07-2023,09:00,27-07-2023,ALLEGRO.EU SA,LU2237380790,Kupno 125 ALLEGRO.EU SA@30 PLN (LU2237380790),,PLN,-3750.00,PLN,1000.00,38f21223-64dc-4a63-8cdd-f793e8e429aa";
        const string oldFormatRow = "27-07-2023,14:09,27-07-2023,ALLEGRO.EU SA,LU2237380790,Sprzedaż 125 ALLEGRO.EU SA@34,5 PLN (LU2237380790),,PLN,4312.50,PLN,4312.50,38f21223-64dc-4a63-8cdd-f793e8e429bc";
        const string newFormatPurchaseRow = "27-07-2023,09:00,27-07-2023,ALLEGRO.EU SA,LU2237380790,\"Kupno 125 ALLEGRO.EU SA@30 PLN (LU2237380790)\",,PLN,\"-3750,00\",PLN,\"1000,00\",38f21223-64dc-4a63-8cdd-f793e8e429aa";
        const string newFormatRow = "27-07-2023,14:09,27-07-2023,ALLEGRO.EU SA,LU2237380790,\"Sprzedaż 125 ALLEGRO.EU SA@34,5 PLN (LU2237380790)\",,PLN,\"4312,50\",PLN,\"4312,50\",38f21223-64dc-4a63-8cdd-f793e8e429bc";

        using var firstImportStream = BuildCsvStream(header, oldFormatPurchaseRow, oldFormatRow);
        using var secondImportStream = BuildCsvStream(header, newFormatPurchaseRow, newFormatRow);

        var firstResult = await harness.Handler.Handle(
            new ImportFromCsvCommand("user-csv-format", "user-csv-format@wa.local", "aad", firstImportStream),
            CancellationToken.None);

        var secondResult = await harness.Handler.Handle(
            new ImportFromCsvCommand("user-csv-format", "user-csv-format@wa.local", "aad", secondImportStream),
            CancellationToken.None);

        firstResult.Errors.Should().BeEmpty();
        secondResult.Errors.Should().BeEmpty();
        firstResult.TransactionsImported.Should().Be(2);
        secondResult.TransactionsImported.Should().Be(0);
        secondResult.DuplicatesSkipped.Should().Be(2);

        var transactions = await harness.DbContext.Transactions
            .AsNoTracking()
            .Where(transaction => transaction.UserId == "user-csv-format")
            .ToListAsync();

        transactions.Should().HaveCount(2);
        transactions.Should().ContainSingle(transaction => transaction.Type == TransactionType.Sale);
        transactions.Should().ContainSingle(transaction => transaction.Type == TransactionType.Purchase);
    }

    private static Stream BuildCsvStream(string header, params string[] rows)
    {
        var csv = string.Join(Environment.NewLine, [header, .. rows]) + Environment.NewLine;
        return new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
    }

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
        users.Should().ContainSingle(user => user.Id == "user-1" && user.DisplayName == "user-1@wa.local" && user.IdentityProvider == "aad");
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

    [Fact]
    public async Task Handle_GbxPrices_AreNormalizedToGbpForStoredBuyAndSalePrices()
    {
        await using var harness = new ImportTestHarness();

        using var csvStream = new CsvImportBuilder()
            .AddRow(TestDates.UtcDate(2026, 9, 1, 10, 0), TestDates.UtcDate(2026, 9, 2), "London Stock", "GB0000000001", "10 shares purchase @1 298 GBX", 1m, "GBP", -129.80m, "GBP", 5000m, "ORD-GBX-BUY-1")
            .AddRow(TestDates.UtcDate(2026, 9, 5, 12, 0), TestDates.UtcDate(2026, 9, 6), "London Stock", "GB0000000001", "10 shares sale @1 400 GBX", 1m, "GBP", 140m, "GBP", 5140m, "ORD-GBX-SELL-1")
            .BuildStream();

        var command = new ImportFromCsvCommand("user-gbx", "user-gbx@wa.local", "aad", csvStream);

        var result = await harness.Handler.Handle(command, CancellationToken.None);

        result.Errors.Should().BeEmpty();
        result.Warnings.Should().BeEmpty();

        var buyTransaction = await harness.DbContext.Transactions
            .AsNoTracking()
            .SingleAsync(transaction => transaction.UserId == "user-gbx" && transaction.Type == TransactionType.Purchase);

        var saleTransaction = await harness.DbContext.Transactions
            .AsNoTracking()
            .SingleAsync(transaction => transaction.UserId == "user-gbx" && transaction.Type == TransactionType.Sale);

        buyTransaction.CurrencyCode.Should().Be("GBP");
        saleTransaction.CurrencyCode.Should().Be("GBP");
        buyTransaction.Price.Should().Be(12.98m);
        saleTransaction.Price.Should().Be(14.00m);

        var purchaseLot = await harness.DbContext.PurchaseLots
            .AsNoTracking()
            .SingleAsync(lot => lot.UserId == "user-gbx");

        purchaseLot.PricePerUnit.Should().Be(12.98m);
    }

    [Fact]
    public async Task Handle_SaleDescriptionWithLeadingText_StillImportsSale()
    {
        await using var harness = new ImportTestHarness();

        using var csvStream = new CsvImportBuilder()
            .AddRow(TestDates.UtcDate(2026, 10, 1, 10, 0), TestDates.UtcDate(2026, 10, 2), "Acme Corp", "US0000000001", "Purchase 10 shares @100.00", 1m, "USD", -1000m, "USD", 9000m, "ORD-TEXT-BUY-1")
            .AddRow(TestDates.UtcDate(2026, 10, 5, 11, 0), TestDates.UtcDate(2026, 10, 6), "Acme Corp", "US0000000001", "Sale 5 shares @120.00", 1m, "USD", 600m, "USD", 9600m, "ORD-TEXT-SELL-1")
            .BuildStream();

        var command = new ImportFromCsvCommand("user-text-sale", "user-text-sale@wa.local", "aad", csvStream);

        var result = await harness.Handler.Handle(command, CancellationToken.None);

        result.Errors.Should().BeEmpty();
        result.Warnings.Should().BeEmpty();
        result.TransactionsImported.Should().Be(2);
        result.LotAllocationsCreated.Should().Be(1);

        var salesCount = await harness.DbContext.Transactions
            .AsNoTracking()
            .CountAsync(transaction => transaction.UserId == "user-text-sale" && transaction.Type == TransactionType.Sale);

        salesCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_CommaThreeDecimalsInPrice_ParsesAsDecimalNotThousands()
    {
        await using var harness = new ImportTestHarness();

        using var csvStream = new CsvImportBuilder()
            .AddRow(TestDates.UtcDate(2026, 10, 1, 10, 0), TestDates.UtcDate(2026, 10, 2), "Comms ETF", "IE00BDDRF478", "Kupno 10 ISH SP500 COMMS@9,330 USD (IE00BDDRF478)", 1m, "USD", -93.30m, "USD", 1000m, "ORD-DEC-BUY-1")
            .AddRow(TestDates.UtcDate(2026, 10, 5, 11, 0), TestDates.UtcDate(2026, 10, 6), "Comms ETF", "IE00BDDRF478", "Sprzedaż 1 ISH SP500 COMMS@8,816 USD (IE00BDDRF478)", 1m, "USD", 8.82m, "USD", 1008.82m, "ORD-DEC-SELL-1")
            .BuildStream();

        var command = new ImportFromCsvCommand("user-decimal", "user-decimal@wa.local", "aad", csvStream);

        var result = await harness.Handler.Handle(command, CancellationToken.None);

        result.Errors.Should().BeEmpty();
        result.Warnings.Should().BeEmpty();
        result.TransactionsImported.Should().Be(2);

        var buy = await harness.DbContext.Transactions
            .AsNoTracking()
            .SingleAsync(transaction => transaction.UserId == "user-decimal" && transaction.Type == TransactionType.Purchase);

        var sale = await harness.DbContext.Transactions
            .AsNoTracking()
            .SingleAsync(transaction => transaction.UserId == "user-decimal" && transaction.Type == TransactionType.Sale);

        buy.Price.Should().Be(9.33m);
        sale.Price.Should().Be(8.816m);
    }

    [Fact]
    public async Task Handle_BuyAndSellInPln_ComputesPlnResultsWithoutExchangeRateRecords()
    {
        await using var harness = new ImportTestHarness();

        using var csvStream = new CsvImportBuilder()
            .AddRow(TestDates.UtcDate(2026, 11, 1, 10, 0), TestDates.UtcDate(2026, 11, 2), "Polski ETF", "PL0000000001", "10 shares purchase @100.00", 1m, "PLN", -1000m, "PLN", 4000m, "ORD-PLN-BUY-1")
            .AddRow(TestDates.UtcDate(2026, 11, 10, 10, 0), TestDates.UtcDate(2026, 11, 11), "Polski ETF", "PL0000000001", "10 shares sale @120.00", 1m, "PLN", 1200m, "PLN", 5200m, "ORD-PLN-SELL-1")
            .BuildStream();

        var importCommand = new ImportFromCsvCommand("user-pln", "user-pln@wa.local", "aad", csvStream);
        var importResult = await harness.Handler.Handle(importCommand, CancellationToken.None);

        importResult.Errors.Should().BeEmpty();
        importResult.Warnings.Should().BeEmpty();

        var saleQueryHandler = new GetSalesQueryHandler(new LotAllocationRepository(harness.DbContext));
        var sales = await saleQueryHandler.Handle(new GetSalesQuery("user-pln"), CancellationToken.None);

        sales.Should().ContainSingle();
        var sale = sales.Single();

        sale.TotalResult.Should().Be(200m);
        sale.TotalResultPln.Should().Be(200m);
        sale.ExchangeRate.Should().NotBeNull();
        sale.ExchangeRate!.CurrencyCode.Should().Be("PLN");
        sale.ExchangeRate.Rate.Should().Be(1m);

        sale.Allocations.Should().ContainSingle();
        var allocation = sale.Allocations.Single();
        allocation.ResultPerUnit.Should().Be(20m);
        allocation.ResultPerUnitPln.Should().Be(20m);
        allocation.TotalResult.Should().Be(200m);
        allocation.TotalResultPln.Should().Be(200m);
        allocation.PurchaseExchangeRate.Should().NotBeNull();
        allocation.PurchaseExchangeRate!.CurrencyCode.Should().Be("PLN");
        allocation.PurchaseExchangeRate.Rate.Should().Be(1m);
    }
}
