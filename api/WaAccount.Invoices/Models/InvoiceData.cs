namespace WaAccount.Invoices.Models;

public record InvoiceData(
    string InvoiceNumber, 
    DateTime InvoiceDate, 
    DateTime SaleDate, 
    DateTime PaymentDueBy, 
    Ammount Management, 
    Ammount Coding, 
    Ammount Total, 
    string PurchaseNumber);

