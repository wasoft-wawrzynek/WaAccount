using CsvHelper.Configuration.Attributes;

namespace WaAccount.Investments.Import.Degiro.Models;

public class AccountCsvRow
{
    [Index(0), Format("dd-MM-yyyy")]
    public DateTime BookingDate { get; set; }
    [Index(1)]
    public TimeSpan BookingTime { get; set; }
    [Index(2), Format("d-MM-yyyy")]
    public DateTime ValueDate { get; set; }
    [Index(3)]
    public string? Product { get; set; }
    [Index(4)]
    public string? Isin { get; set; }
    [Index(5)]
    public string Description { get; set; }
    [Index(6)]
    public decimal? ExchangeRate { get; set; }
    [Index(7)]
    public string? ChangeCurrency { get; set; }
    [Index(8)]
    public decimal? ChangeValue { get; set; }
    [Index(9)]
    public string BalanceCurrency { get; set; }
    [Index(10)]
    public decimal BalanceValue { get; set; }
    [Index(11)]
    public string? TransactionId { get; set; }
}
