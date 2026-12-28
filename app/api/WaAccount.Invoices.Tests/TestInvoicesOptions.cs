using WaAccount.Invoices.Configuration;

namespace WaAccount.Invoices.Tests;

internal static class TestInvoicesOptions
{
    public static InvoicesOptions Create() => new()
    {
        BaseFolderId = "test-folder-id",
        RecipientEmail = "recipient@example.com",
        RecipientName = "Test Recipient",
        PurchaseNumber = "PO-2026-001",
        SpreadsheetId = "test-spreadsheet-id",
        Resend = new ResendSettings { FromName = "Test Sender" },
        ContractDate = "01.02.2020",
        Seller = new SellerDetails
        {
            Name = "Test Seller",
            AddressLine1 = "Seller Street 1",
            AddressLine2 = "00-001 Sellertown",
            TaxId = "1111111111",
            BankAccount = "11 1111 1111 (Test Bank)",
            Signatory = "Sam Seller"
        },
        Buyer = new BuyerDetails
        {
            Name = "Test Buyer",
            AddressLine1 = "Buyer Street 2",
            AddressLine2 = "00-002 Buyertown",
            TaxId = "2222222222",
            CompanyNumber = "0000000002"
        }
    };
}
