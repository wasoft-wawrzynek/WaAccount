using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface ITransactionRepository
{
    Task<Product?> GetProductByIsinAsync(string code);
    Task<Holding?> GetOldestHoldingAsync(Product product);
    Task<IEnumerable<Dividend>> GetDividends(DateTime startDate, DateTime endDate);
    Task<IEnumerable<Fee>> GetFees(DateTime startDate, DateTime endDate);
    Task<IEnumerable<Sale>> GetSales(DateTime startDate, DateTime endDate);

    Task AddProductAsync(Product product);
    Task AddDividendAsync(Dividend dividend);
    Task AddFeeAsync(Fee fee);
    Task AddPurchaseAsync(Purchase purchase);
    Task AddSaleAsync(Sale dbSale);
    Task AddHoldingAsync(Holding holding);

    Task UpdateHoldingAsync(Holding holding);

    Task SaveChangesAsync();
}
