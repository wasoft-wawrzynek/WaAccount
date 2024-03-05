using WaBookkeep.Database.Models;

namespace WaBookkeep.Database.Repositories;

internal interface ITransactionRepository
{
    Task<Product?> GetProductByIsinAsync(string code);
    Task<Product> AddProductAsync(Product product);
}
