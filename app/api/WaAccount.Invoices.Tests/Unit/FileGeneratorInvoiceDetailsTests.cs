using System.Xml.Linq;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Services.Email;
using WaAccount.Invoices.Services.Storage;

namespace WaAccount.Invoices.Tests.Unit;

public class FileGeneratorInvoiceDetailsTests
{
    private readonly InvoicesOptions _options = TestInvoicesOptions.Create();

    public static TheoryData<string, Action<InvoicesOptions>> RequiredSettings => new()
    {
        { "Invoices__Seller__Name", o => o.Seller.Name = "" },
        { "Invoices__Seller__AddressLine1", o => o.Seller.AddressLine1 = "" },
        { "Invoices__Seller__AddressLine2", o => o.Seller.AddressLine2 = "" },
        { "Invoices__Seller__TaxId", o => o.Seller.TaxId = "" },
        { "Invoices__Seller__BankAccount", o => o.Seller.BankAccount = "" },
        { "Invoices__Seller__Signatory", o => o.Seller.Signatory = " " },
        { "Invoices__Buyer__Name", o => o.Buyer.Name = "" },
        { "Invoices__Buyer__AddressLine1", o => o.Buyer.AddressLine1 = "" },
        { "Invoices__Buyer__AddressLine2", o => o.Buyer.AddressLine2 = "" },
        { "Invoices__Buyer__TaxId", o => o.Buyer.TaxId = "" },
        { "Invoices__Buyer__CompanyNumber", o => o.Buyer.CompanyNumber = "" },
        { "Invoices__ContractDate", o => o.ContractDate = "" },
    };

    [Fact]
    public async Task ReplacePlaceholders_RealTemplate_PrintsEveryInvoiceDetailAndLeavesNoPlaceholder()
    {
        var result = CreateSut().ReplacePlaceholders(await ReadTemplateAsync(), CreateInvoiceData());

        var text = XDocument.Parse(result).Root!.Value;
        text.Should().ContainAll(
            "Test Seller", "Seller Street 1", "00-001 Sellertown", "NIP: 1111111111", "11 1111 1111 (Test Bank)", "Sam Seller",
            "Test Buyer", "Buyer Street 2", "00-002 Buyertown", "NIP: 2222222222", "KRS: 0000000002",
            "umowy z dnia 01.02.2020 / ", "contract (date: 01.02.2020)");
        result.Should().NotContain("{{");
    }

    [Fact]
    public async Task ReplacePlaceholders_ValueWithXmlCharacters_KeepsTheSvgValid()
    {
        _options.Buyer.Name = "Smith & Sons <Test> \"Ltd\"";

        var result = CreateSut().ReplacePlaceholders(await ReadTemplateAsync(), CreateInvoiceData());

        var parse = () => XDocument.Parse(result);
        parse.Should().NotThrow().Which.Root!.Value.Should().Contain("Smith & Sons <Test> \"Ltd\"");
    }

    [Theory]
    [MemberData(nameof(RequiredSettings))]
    public async Task GenerateInvoicePdf_SettingMissing_ThrowsNamingOnlyThatSetting(string settingName, Action<InvoicesOptions> clear)
    {
        clear(_options);

        var generate = () => CreateSut().GenerateInvoicePdfAsync(CreateInvoiceData());

        (await generate.Should().ThrowAsync<InvalidOperationException>())
            .WithMessage($"Missing invoice settings: {settingName}");
    }

    [Fact]
    public async Task GenerateInvoicePdf_SeveralSettingsMissing_NamesAllOfThem()
    {
        _options.Seller.TaxId = "";
        _options.ContractDate = "";

        var generate = () => CreateSut().GenerateInvoicePdfAsync(CreateInvoiceData());

        (await generate.Should().ThrowAsync<InvalidOperationException>())
            .WithMessage("Missing invoice settings: Invoices__Seller__TaxId, Invoices__ContractDate");
    }

    [Fact]
    public async Task DeliverInvoice_SettingMissing_UploadsAndSendsNothing()
    {
        _options.Seller.BankAccount = "";
        var emailService = Substitute.For<IEmailService>();
        var storage = Substitute.For<IInvoiceStorage>();
        var delivery = new InvoiceDeliveryService(Substitute.For<ILogger<InvoiceDeliveryService>>(), CreateSut(), emailService, storage);

        var result = await delivery.DeliverInvoiceAsync(CreateInvoiceData(), new EmailRecipient { Email = "recipient@example.com", Name = "Test Recipient" }, "test-folder-id");

        result.Should().BeOfType<ProcessInvoiceResult.ProcessingError>()
            .Which.ErrorMessage.Should().Contain("Invoices__Seller__BankAccount");
        storage.ReceivedCalls().Should().BeEmpty();
        emailService.ReceivedCalls().Should().BeEmpty();
    }

    private FileGenerator CreateSut() => new(Substitute.For<ILogger<FileGenerator>>(), Options.Create(_options));

    private static Task<string> ReadTemplateAsync() => File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Resources", "Invoice_template.svg"));

    private static InvoiceData CreateInvoiceData() => new(
        InvoiceNumber: "1/03/2026",
        InvoiceDate: new DateTime(2026, 3, 31),
        SaleDate: new DateTime(2026, 3, 31),
        PaymentDueBy: new DateTime(2026, 4, 14),
        HourlyRate: new Amount(100),
        ManagementHours: 20,
        CodingHours: 80,
        AdditionalServices: null,
        PurchaseNumber: "PO-2026-001");
}
