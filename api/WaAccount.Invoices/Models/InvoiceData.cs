namespace WaAccount.Invoices.Models;

public record InvoiceData(
    string InvoiceNumber, 
    DateTime InvoiceDate, 
    DateTime SaleDate, 
    DateTime PaymentDueBy, 
    Amount Management, 
    Amount Coding, 
    Amount Total, 
    string PurchaseNumber);

