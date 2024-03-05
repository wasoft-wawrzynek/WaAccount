using WaBookkeep.Database.Models;

namespace WaBookkeep.Database.Repositories.InMemory;

public class TransactionRepository : ITransactionRepository
{
    private readonly List<Product> _products = new List<Product>();

    public Task<Product?> GetProductByIsinAsync(string isin) => Task.FromResult(_products.FirstOrDefault(p => p.Isin == isin));

    public Task<Product> AddProductAsync(Product product)
    {
        product.Id = _products.Count + 1;
        _products.Add(product);
        return Task.FromResult(product);
    }
}