using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Services;

public class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly IExchangeRateService _exchangeRateService;

    public TransactionService(ITransactionRepository transactionRepository, IExchangeRateService exchangeRateService)
    {
        _transactionRepository = transactionRepository;
        _exchangeRateService = exchangeRateService;
    }

    public async Task<bool> ProcessDividendAsync(Models.Dividend dividend)
    {
        var product = await GetOrCreateProductAsync(dividend.ProductName, dividend.ProductIsin);

        var exchange = await ExchangeCurrency(dividend.Currency, dividend.Amount, dividend.Timestamp);

        var dbDividend = new Database.Models.Dividend
        {
            Timestamp = dividend.Timestamp,
            Amount = dividend.Amount,
            Currency = dividend.Currency,
            Product = product,
            ExchangeRate = exchange.ExchangeRate,
            Value = exchange.Value,
            ValueDate = exchange.ValueDate
        };
        await _transactionRepository.AddDividendAsync(dbDividend);

        await _transactionRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ProcessFee(Models.Fee fee)
    {
        var exchange = await ExchangeCurrency(fee.Currency, fee.Amount, fee.Timestamp);

        var dbFee = new Database.Models.Fee
        {
            Timestamp = fee.Timestamp,
            Description = $"{fee.Description}{(string.IsNullOrEmpty(fee.ProductName) ? string.Empty : $" ({fee.ProductName} - {fee.ProductIsin})")}",
            Amount = fee.Amount,
            Currency = fee.Currency,
            ExchangeRate = exchange.ExchangeRate,
            Value = exchange.Value,
            ValueDate = exchange.ValueDate
        };
        await _transactionRepository.AddFeeAsync(dbFee);

        await _transactionRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ProcessPurchase(Models.Trade purchase)
    {
        var product = await GetOrCreateProductAsync(purchase.ProductName, purchase.ProductIsin);

        var dbPurchase = new Database.Models.Purchase
        {
            Timestamp = purchase.Timestamp,
            Currency = purchase.Currency,
            UnitPrice = purchase.UnitPrice,
            TotalPrice = purchase.TotalPrice,
            Quantity = purchase.Quantity,
            Product = product
        };

        await _transactionRepository.AddPurchaseAsync(dbPurchase);
        
        var exchange = await ExchangeCurrency(purchase.Currency, purchase.UnitPrice, purchase.Timestamp);
        var holding = new Database.Models.Holding
        {
            Timestamp = purchase.Timestamp,
            Available = purchase.Quantity,
            Product = product,
            UnitPrice = purchase.UnitPrice,
            Currency = purchase.Currency,
            ExchangeRate = exchange.ExchangeRate,
            UnitValue = exchange.Value,
            ValueDate = exchange.ValueDate
        };
        await _transactionRepository.AddHoldingAsync(holding);

        await _transactionRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ProcessSale(Models.Trade trade)
    {
        var sharesToProcess = -trade.Quantity;
        var product = await GetOrCreateProductAsync(trade.ProductName, trade.ProductIsin);
        var exchange = await ExchangeCurrency(trade.Currency, trade.UnitPrice, trade.Timestamp);

        var dbSale = new Database.Models.Sale
        {
            Timestamp = trade.Timestamp,
            Currency = trade.Currency,
            UnitPrice = trade.UnitPrice,
            TotalPrice = trade.TotalPrice,
            Quantity = sharesToProcess,
            ExchangeRate = exchange.ExchangeRate,
            UnitValue = exchange.Value,
            ValueDate = exchange.ValueDate,
            Product = product
        };

        dbSale.SaleItems = new List<SaleItem>();
        while (sharesToProcess > 0)
        {
            var holding = await _transactionRepository.GetOldestHoldingAsync(product);
            if (holding == null)
            {
                throw new ArgumentOutOfRangeException($"Attempting to sell more shares than available: {sharesToProcess} shares of {product.Name}");
            }

            var inBatch = Math.Min(sharesToProcess, holding.Available);

            holding.Available -= inBatch;
            await _transactionRepository.UpdateHoldingAsync(holding);

            dbSale.SaleItems.Add(new SaleItem { Holding = holding, Quantity = inBatch });
            sharesToProcess -= inBatch;
        }

        await _transactionRepository.AddSaleAsync(dbSale);

        await _transactionRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ProcessTransactions(IEnumerable<Models.ITransaction> transactions)
    {
        var success = true;
        foreach (var transaction in transactions.OrderBy(t => t.Timestamp)) 
        {
            switch (transaction)
            {
                case Models.Dividend dividend:
                    success &= await ProcessDividendAsync(dividend);
                    break;

                case Models.Fee fee: 
                    success &= await ProcessFee(fee);
                    break;

                case Models.Trade trade:
                    success &= trade.Quantity > 0 ? await ProcessPurchase(trade) : await ProcessSale(trade);
                    break;

                default:
                    throw new ArgumentException($"Unknown transaction type: {transaction.GetType()}");
            }
        }

        return success;
    }

    private async Task<Database.Models.Product> GetOrCreateProductAsync(string name, string isin)
    {
        var dbProduct = await _transactionRepository.GetProductByIsinAsync(isin);
        if (dbProduct != null)
        {
            return dbProduct;
        }

        dbProduct = new Database.Models.Product
        {
            Isin = isin,
            Name = name
        };

        await _transactionRepository.AddProductAsync(dbProduct);
        await _transactionRepository.SaveChangesAsync();
        return dbProduct;
    }

    private async Task<(decimal ExchangeRate, decimal Value, DateOnly ValueDate)> ExchangeCurrency(string currency, decimal amount, DateTime payDate)
    {
        (var rate, var rateDate) = await _exchangeRateService.GetLastAverageRateAsync(currency, DateOnly.FromDateTime(payDate.Date.AddDays(-1)));
        return (rate, amount * rate, rateDate);
    }
}
