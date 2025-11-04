using WaAccount.Investments.Models;

namespace WaAccount.Investments.Services;

public interface ITransactionService
{
    Task<bool> ProcessTransactions(IEnumerable<ITransaction> transactions);
    Task<bool> ProcessPurchase(Trade purchase);
    Task<bool> ProcessSale(Trade sale);
    Task<bool> ProcessDividendAsync(Dividend dividend);
    Task<bool> ProcessFee(Fee fee);
}
