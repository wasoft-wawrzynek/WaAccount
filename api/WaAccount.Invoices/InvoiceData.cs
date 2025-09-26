namespace WaAccount.Invoices;

public record InvoiceData(string InvoiceNumber, DateTimeOffset InvoiceDate, DateTimeOffset SaleDate, DateTimeOffset PaymentDueBy, Ammount Management, Ammount Coding, Ammount Total, string PurchaseNumber);

