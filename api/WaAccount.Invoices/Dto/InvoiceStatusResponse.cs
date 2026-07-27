namespace WaAccount.Invoices.Dto;

public class InvoiceStatusResponse
{
    public required int Year { get; set; }
    public required int Month { get; set; }
    public required bool IsTimeLogReady { get; set; }
    public required bool IsAlreadyGenerated { get; set; }
    public string? TimeLogSheetUrl { get; set; }
    public string? DriveFileUrl { get; set; }
    public InvoicePreview? Invoice { get; set; }
}

public class InvoicePreview
{
    public required string InvoiceNumber { get; set; }
    public required DateTime InvoiceDate { get; set; }
    public required DateTime PaymentDueBy { get; set; }
    public required double BaseAmountNet { get; set; }
    public required double ManagementNet { get; set; }
    public required double ManagementGross { get; set; }
    public required double CodingNet { get; set; }
    public required double CodingGross { get; set; }
    public double? AdditionalServicesNet { get; set; }
    public required double TotalNet { get; set; }
    public required double TotalGross { get; set; }
    public required string PurchaseNumber { get; set; }
    public HolidayFundCalculation? HolidayFund { get; set; }
}

public class HolidayFundCalculation
{
    public required double ExpectedNetIncome { get; set; }
    public required double ActualNetIncome { get; set; }
    public required double FundActionAmount { get; set; }
}
