using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging;
using NSubstitute;
using WaAccount.Degiro.Commands;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Queries;
using WaAccount.Degiro.Services.Export;

namespace WaAccount.Degiro.Tests.Commands;

public class ExportYearSummaryCommandTests
{
    private const string UserId = "user-1";

    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly IYearSummaryWriter _writer = Substitute.For<IYearSummaryWriter>();
    private readonly ExportYearSummaryCommandHandler _handler;

    public ExportYearSummaryCommandTests()
    {
        _handler = new ExportYearSummaryCommandHandler(Substitute.For<ILogger<ExportYearSummaryCommandHandler>>(), _sender, _writer);
    }

    [Fact]
    public async Task Handle_PassesOnlyRequestedYearOrderedByDate_AndReturnsCountsAndUrl()
    {
        var pitSummaries = new List<PitYearSummary> { new() { Year = 2024 }, new() { Year = 2025 } };
        _sender.Send(Arg.Any<GetSalesQuery>(), Arg.Any<CancellationToken>()).Returns(new List<SaleDetails> { Sale(2025, 6, 1), Sale(2024, 12, 31), Sale(2025, 1, 15) });
        _sender.Send(Arg.Any<GetDividendHistoryQuery>(), Arg.Any<CancellationToken>()).Returns(new List<Dividend> { new() { TransactionDate = new DateTime(2025, 3, 1), CurrencyCode = "USD" }, new() { TransactionDate = new DateTime(2026, 1, 2), CurrencyCode = "USD" } });
        _sender.Send(Arg.Any<GetFeeHistoryQuery>(), Arg.Any<CancellationToken>()).Returns(new List<Fee> { new() { TransactionDate = new DateTime(2025, 2, 1), CurrencyCode = "EUR" } });
        _sender.Send(Arg.Any<GetPitYearSummariesQuery>(), Arg.Any<CancellationToken>()).Returns(pitSummaries);
        _writer.WriteAsync(Arg.Any<YearSummaryData>(), Arg.Any<CancellationToken>()).Returns("sheet-id");

        var result = await _handler.Handle(new ExportYearSummaryCommand(UserId, 2025), CancellationToken.None);

        result.Year.Should().Be(2025);
        result.SpreadsheetUrl.Should().Be("https://docs.google.com/spreadsheets/d/sheet-id/edit");
        result.SalesCount.Should().Be(2);
        result.DividendsCount.Should().Be(1);
        result.FeesCount.Should().Be(1);
        await _writer.Received(1).WriteAsync(Arg.Is<YearSummaryData>(data =>
            data.Year == 2025 &&
            data.PitSummaries == pitSummaries &&
            data.Sales.Select(s => s.TransactionDate).SequenceEqual(new[] { new DateTime(2025, 1, 15), new DateTime(2025, 6, 1) }) &&
            data.Dividends.Count == 1 && data.Fees.Count == 1), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_MissingUserId_ThrowsWithoutWriting()
    {
        var act = () => _handler.Handle(new ExportYearSummaryCommand(" ", 2025), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        await _writer.DidNotReceive().WriteAsync(Arg.Any<YearSummaryData>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(1899)]
    [InlineData(3001)]
    public async Task Handle_YearOutOfRange_ThrowsWithoutWriting(int year)
    {
        var act = () => _handler.Handle(new ExportYearSummaryCommand(UserId, year), CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
        await _writer.DidNotReceive().WriteAsync(Arg.Any<YearSummaryData>(), Arg.Any<CancellationToken>());
    }

    private static SaleDetails Sale(int year, int month, int day) => new() { TransactionDate = new DateTime(year, month, day), CurrencyCode = "USD" };
}
