using FluentAssertions;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Extensions;

namespace WaAccount.Invoices.Tests.Unit;

public class InvoiceDataNamingTests
{
    [Fact]
    public void BuildMonthlyFileName_ShouldUseZeroPaddedMonth()
    {
        var fileName = InvoiceExtensions.BuildFileName(2026, 5);

        fileName.Should().Be("Faktura_1_05_2026.pdf");
    }

    [Fact]
    public void FileName_ShouldMatchMonthlyFileNameConvention()
    {
        var invoiceData = new InvoiceData(
            InvoiceNumber: InvoiceExtensions.BuildInvoiceNumber(2026, 5),
            InvoiceDate: new DateTime(2026, 5, 31),
            SaleDate: new DateTime(2026, 5, 31),
            PaymentDueBy: new DateTime(2026, 6, 14),
            HourlyRate: new Amount(100),
            ManagementHours: 20,
            CodingHours: 80,
            AdditionalServices: null,
            PurchaseNumber: "PO-2026-001");

        invoiceData.FileName.Should().Be(InvoiceExtensions.BuildFileName(2026, 5));
    }
}
