
namespace WaAccount.Investments.Services;

public interface IReportsService
{
    Task<byte[]> GenerateDividendCsv(DateOnly startDate, DateOnly endDate);
    Task<byte[]> GenerateFeeCsv(DateOnly startDate, DateOnly endDate);
    Task<byte[]> GenerateSaleCsv(DateOnly startDate, DateOnly endDate);
    Task<byte[]> GenerateYearReport(int year);
}
