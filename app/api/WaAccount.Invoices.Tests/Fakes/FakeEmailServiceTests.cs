using FluentAssertions;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Services.Email;

namespace WaAccount.Invoices.Tests.Fakes;

public sealed class FakeEmailServiceTests : IDisposable
{
    private readonly TempLocalDirectory _local = new();
    private readonly FakeEmailService _email;

    public FakeEmailServiceTests()
    {
        _email = new FakeEmailService(_local.Directory, new FixedTimeProvider(new DateTimeOffset(2026, 3, 31, 8, 0, 0, TimeSpan.Zero)));
    }

    public void Dispose() => _local.Dispose();

    [Fact]
    public async Task SendInvoiceEmailAsync_WritesMessageAndPdfToOutbox()
    {
        var invoice = new InvoiceData("1/03/2026", new DateTime(2026, 3, 31), new DateTime(2026, 3, 31), new DateTime(2026, 4, 14), new Amount(100), 10, 10, null, "PO-1");
        var pdf = new byte[] { 37, 80, 68, 70 };

        var sent = await _email.SendInvoiceEmailAsync("client@example.com", "Client", invoice, pdf);

        sent.Should().BeTrue();
        var files = Directory.GetFiles(Path.Combine(_local.Directory.Outbox, "mail"));
        var message = files.Single(file => file.EndsWith(".json"));
        Path.GetFileName(message).Should().StartWith("20260331-080000").And.Contain("invoice");
        File.ReadAllText(message).Should().Contain("client@example.com").And.Contain("Faktura_1_03_2026.pdf");
        File.ReadAllBytes(files.Single(file => file.EndsWith(".pdf"))).Should().Equal(pdf);
    }

    [Fact]
    public async Task SendInvoiceReminderEmailAsync_WritesMessageToOutbox()
    {
        var sent = await _email.SendInvoiceReminderEmailAsync("owner@example.com", "Owner", 2026, 3);

        sent.Should().BeTrue();
        var message = Directory.GetFiles(Path.Combine(_local.Directory.Outbox, "mail")).Single();
        Path.GetFileName(message).Should().Contain("reminder");
        File.ReadAllText(message).Should().Contain("owner@example.com").And.Contain("March");
    }
}
