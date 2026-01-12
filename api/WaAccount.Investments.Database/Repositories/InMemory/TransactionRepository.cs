using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories.InMemory;

public class TransactionRepository : ITransactionRepository
{
    private readonly List<Product> _products = new();
    private readonly List<Dividend> _dividends = new();
    private readonly List<Fee> _fees = new();
    private readonly List<Purchase> _purchases = new();
    private readonly List<Sale> _sales = new();
    private readonly List<Holding> _holdings = new();

    public Task<Product?> GetProductByIsinAsync(string isin) => Task.FromResult(_products.FirstOrDefault(p => p.Isin == isin));

    public async Task<Holding?> GetOldestHoldingAsync(Product product) => _holdings.OrderBy(h => h.Timestamp).FirstOrDefault(h => h.Product.Id == product.Id && h.Available > 0);

    public async Task<IEnumerable<Dividend>> GetDividends(DateTime startDate, DateTime endDate) => _dividends.Where(d => d.Timestamp >= startDate && d.Timestamp <= endDate);

    public async Task<IEnumerable<Fee>> GetFees(DateTime startDate, DateTime endDate) => _fees.Where(d => d.Timestamp >= startDate && d.Timestamp <= endDate);

    public async Task<IEnumerable<Sale>> GetSales(DateTime startDate, DateTime endDate) => _sales.Where(d => d.Timestamp >= startDate && d.Timestamp <= endDate);

    public async Task AddProductAsync(Product product)
    {
        product.Id = Guid.NewGuid();
        _products.Add(product);
    }

    public async Task AddDividendAsync(Dividend dividend)
    {
        dividend.Id = Guid.NewGuid();
        _dividends.Add(dividend);
    }

    public async Task AddFeeAsync(Fee fee)
    {
        fee.Id = Guid.NewGuid();
        _fees.Add(fee);
    }

    public async Task AddPurchaseAsync(Purchase purchase)
    {
        purchase.Id = Guid.NewGuid();
        _purchases.Add(purchase);
    }

    public async Task AddSaleAsync(Sale sale)
    {
        sale.Id = Guid.NewGuid();
        _sales.Add(sale);
    }

    public async Task AddHoldingAsync(Holding holding)
    {
        holding.Id = Guid.NewGuid();
        _holdings.Add(holding);
    }

    public Task UpdateHoldingAsync(Holding holding) => Task.CompletedTask;

    public Task SaveChangesAsync() => Task.CompletedTask;
}