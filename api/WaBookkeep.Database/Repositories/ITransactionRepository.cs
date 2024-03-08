using WaBookkeep.Database.Models;

namespace WaBookkeep.Database.Repositories;

public interface ITransactionRepository
{
    Task<Product?> GetProductByIsinAsync(string code);
    Task<Holding?> GetOldestHoldingAsync(Product product);

    Task AddProductAsync(Product product);
    Task AddDividendAsync(Dividend dividend);
    Task AddFeeAsync(Fee fee);
    Task AddPurchaseAsync(Purchase purchase);
    Task AddSaleAsync(Sale dbSale);
    Task AddHoldingAsync(Holding holding);

    Task UpdateHoldingAsync(Holding holding);

    Task SaveChangesAsync();
}
