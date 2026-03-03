namespace WaAccount.Degiro.Database.Models;

public enum TransactionType
{
    Purchase = 1,
    Sale = 2,
    Dividend = 3,
    Interest = 4,
    Fee = 5,
    DepositTransfer = 6,    // Transfer IN money (positive)
    WithdrawalTransfer = 7, // Transfer OUT money (negative)
    FxCredit = 8,           // Currency exchange credit (selling one currency)
    FxWithdrawal = 9,       // Currency exchange withdrawal (buying another currency)
    Sweep = 10,             // Cash sweep transfers
    FundConversionBuy = 11, // Internal fund conversion purchase (platform-internal)
    FundConversionSell = 12 // Internal fund conversion sale (platform-internal)
}

public class Transaction
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public TransactionType Type { get; set; }
    
    public int? ProductId { get; set; } // Null for non-product transactions (transfers, fees, etc.)
    
    public string CurrencyCode { get; set; } = null!; // Currency of the transaction amount

    public DateTime TransactionDate { get; set; } // Event date from platform
    
    public DateTime ExecutionDate { get; set; } // Settlement/Processing date
    
    public decimal Amount { get; set; } // Signed amount (positive for in, negative for out)
    
    public decimal? Price { get; set; } // Price per unit for buy/sell transactions
    
    public decimal? Quantity { get; set; } // Number of units for buy/sell transactions
    
    public decimal? FxRate { get; set; } // Exchange rate for FX transactions
    
    public decimal? BalanceAfter { get; set; } // Cash balance after transaction in the transaction currency
    
    public string? Description { get; set; } // Transaction description/notes
    
    public string? ExternalId { get; set; } // Platform's transaction ID or order ID for linking related transactions

    public string? ImportKey { get; set; } // Deterministic key for idempotent CSV imports
    
    // Foreign key to ExchangeRate for conversion (tracks rate date and publish date)
    public int? ExchangeRateId { get; set; } // Exchange rate used for conversion
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public User User { get; set; } = null!;
    public FinancialProduct? Product { get; set; }
    public ExchangeRate? ExchangeRate { get; set; }
}
