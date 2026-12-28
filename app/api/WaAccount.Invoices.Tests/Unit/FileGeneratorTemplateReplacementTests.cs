using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Helpers;
using WaAccount.Invoices.Services;

namespace WaAccount.Invoices.Tests.Unit;

public class FileGeneratorTemplateReplacementTests
{
    [Fact]
    public void ReplacePlaceholders_ShouldInsertDynamicAmountInWords()
    {
        var logger = Substitute.For<ILogger<FileGenerator>>();
        var sut = new FileGenerator(logger, Options.Create(TestInvoicesOptions.Create()));
        var invoiceData = CreateInvoiceData();
        const string template = "{{total_in_words_line1}}|{{total_in_words_line2}}|{{total_brutto}}|{{invoice_number}}";

        var result = sut.ReplacePlaceholders(template, invoiceData);

        var segments = result.Split('|');
        segments.Should().HaveCount(4);

        var mergedAmountInWords = string.IsNullOrWhiteSpace(segments[1])
            ? segments[0]
            : $"{segments[0]} {segments[1]}";

        mergedAmountInWords.Should().Be(AmountInWordsHelper.ToPolishZlotyInWords(invoiceData.Total.Gross));
        segments[2].Should().Be(invoiceData.Total.Gross.ToAmountString());
        segments[3].Should().Be(invoiceData.InvoiceNumber);

        result.Should().NotContain("{{total_in_words_line1}}");
        result.Should().NotContain("{{total_in_words_line2}}");
    }

    [Fact]
    public void InvoiceTemplate_ShouldContainDynamicInWordsPlaceholders()
    {
        var templatePath = Path.Combine(AppContext.BaseDirectory, "Resources", "Invoice_template.svg");
        var template = File.ReadAllText(templatePath);

        template.Should().Contain("{{total_in_words_line1}}");
        template.Should().Contain("{{total_in_words_line2}}");
        template.Should().NotContain("ote 07/100");
    }

    private static InvoiceData CreateInvoiceData()
    {
        return new InvoiceData(
            InvoiceNumber: "1/03/2026",
            InvoiceDate: new DateTime(2026, 3, 31),
            SaleDate: new DateTime(2026, 3, 31),
            PaymentDueBy: new DateTime(2026, 4, 14),
            HourlyRate: new Amount(29409),
            ManagementHours: 0,
            CodingHours: 1,
            AdditionalServices: null,
            PurchaseNumber: "PO-2026-001");
    }
}