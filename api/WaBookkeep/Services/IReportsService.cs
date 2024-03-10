
namespace WaBookkeep.Services;

public interface IReportsService
{
    Task<string> GenerateDividendCsv(DateOnly startDate, DateOnly endDate);
    Task<string> GenerateFeeCsv(DateOnly startDate, DateOnly endDate);
    Task<string> GenerateSaleCsv(DateOnly startDate, DateOnly endDate);
}
