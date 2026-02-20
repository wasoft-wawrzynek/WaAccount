using System.Globalization;
using System.Text.RegularExpressions;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;

namespace WaAccount.Degiro.Services;

public interface IImportService
{
	Task<ImportResult> ImportFromCsvAsync(string userId, string userEmail, string identityProvider, Stream csvStream, CancellationToken cancellationToken = default);
}

public class ImportService(
	IFinancialProductRepository productRepository,
	ITransactionRepository transactionRepository,
	IPurchaseLotRepository lotRepository,
	ILotAllocationRepository allocationRepository,
	IPositionRepository positionRepository,
	IExchangeRateService exchangeRateService,
	IUserRepository userRepository) : IImportService
{
	private readonly IFinancialProductRepository _productRepository = productRepository;
	private readonly ITransactionRepository _transactionRepository = transactionRepository;
	private readonly IPurchaseLotRepository _lotRepository = lotRepository;
	private readonly ILotAllocationRepository _allocationRepository = allocationRepository;
	private readonly IPositionRepository _positionRepository = positionRepository;
	private readonly IExchangeRateService _exchangeRateService = exchangeRateService;
	private readonly IUserRepository _userRepository = userRepository;

	public async Task<ImportResult> ImportFromCsvAsync(string userId, string userEmail, string identityProvider, Stream csvStream, CancellationToken cancellationToken = default)
	{
		var result = new ImportResult();

		await EnsureUserExistsAsync(userId, userEmail, identityProvider, cancellationToken);
		var rows = ParseCsv(csvStream);

		// Process in chronological order (oldest first)
		var sortedRows = rows.OrderBy(r => r.ExecutionDate).ThenBy(r => r.TransactionDateTime).ToList();

		foreach (var row in sortedRows)
		{
			try
			{
				await ProcessRowAsync(userId, row, result, cancellationToken);
			}
			catch (Exception ex)
			{
				result.Errors.Add($"Row {row.RowIndex}: Error processing transaction (Date: {row.ExecutionDate:yyyy-MM-dd}, Description: {row.Description}): {ex.Message}");
			}
		}

		return result;
	}

	private async Task EnsureUserExistsAsync(string userId, string userEmail, string identityProvider, CancellationToken cancellationToken)
	{
		var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
		if (user == null)
		{
			await _userRepository.AddAsync(userId, userEmail, identityProvider, cancellationToken);
		}
	}

	private async Task ProcessRowAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken)
	{
		// Identify transaction type and process accordingly
		var transactionType = IdentifyTransactionType(row);

		switch (transactionType)
		{
			case TransactionType.Buy:
				await ProcessBuyTransactionAsync(userId, row, result, cancellationToken);
				break;

			case TransactionType.Sell:
				await ProcessSellTransactionAsync(userId, row, result, cancellationToken);
				break;

			case TransactionType.Dividend:
				await ProcessDividendTransactionAsync(userId, row, result, cancellationToken);
				break;

			case TransactionType.Fee:
				await ProcessFeeTransactionAsync(userId, row, result, cancellationToken);
				break;

			case TransactionType.Interest:
				await ProcessInterestTransactionAsync(userId, row, result, cancellationToken);
				break;

			case TransactionType.FxCredit:
			case TransactionType.FxWithdrawal:
				await ProcessFxTransactionAsync(userId, row, transactionType, result, cancellationToken);
				break;

			case TransactionType.DepositTransfer:
			case TransactionType.WithdrawalTransfer:
			case TransactionType.Sweep:
				await ProcessTransferTransactionAsync(userId, row, transactionType, result, cancellationToken);
				break;

			case TransactionType.FundConversionBuy:
			case TransactionType.FundConversionSell:
				await ProcessFundConversionTransactionAsync(userId, row, transactionType, result, cancellationToken);
				break;

			default:
				result.Warnings.Add($"Unknown transaction type for row {row.RowIndex}: {row.Description}");
				break;
		}
	}

	private async Task ProcessBuyTransactionAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(row.Isin) || string.IsNullOrWhiteSpace(row.ProductName))
		{
			result.Warnings.Add($"Row {row.RowIndex}: Missing product info for buy transaction: {row.Description}");
			return;
		}

		var product = await _productRepository.GetByIsinAsync(row.Isin, cancellationToken) ?? await _productRepository.AddAsync(row.Isin, row.ProductName, cancellationToken);

		var (quantity, pricePerUnit) = ParseBuySellDetails(row.Description);

		if (!quantity.HasValue || !pricePerUnit.HasValue)
		{
			result.Warnings.Add($"Row {row.RowIndex}: Could not parse buy details: {row.Description}");
			return;
		}

		var currencyCode = row.ChangeCurrency ?? "EUR";

		int? exchangeRateId = null;
		if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			var exchangeRate = await _exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, row.ExecutionDate, cancellationToken);
			if (exchangeRate == null)
			{
				result.Errors.Add($"Row {row.RowIndex}: Could not obtain exchange rate for {currencyCode} on {row.ExecutionDate:yyyy-MM-dd}");
				return;
			}
			exchangeRateId = exchangeRate.Id;
		}

		var transaction = new Transaction
		{
			UserId = userId,
			Type = TransactionType.Buy,
			ProductId = product.Id,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			Price = pricePerUnit.Value,
			Quantity = quantity.Value,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId,
			ExchangeRateId = exchangeRateId
		};

		transaction = await _transactionRepository.AddAsync(transaction, cancellationToken);

		int? lotExchangeRateId = null;
		if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			var exchangeRate = await _exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, row.ExecutionDate, cancellationToken);
			if (exchangeRate == null)
			{
				result.Errors.Add($"Row {row.RowIndex}: Could not obtain exchange rate for {currencyCode} on {row.ExecutionDate:yyyy-MM-dd}");
				return;
			}
			lotExchangeRateId = exchangeRate.Id;
		}

		var lot = new PurchaseLot
		{
			UserId = userId,
			ProductId = product.Id,
			TransactionId = transaction.Id,
			QuantityPurchased = quantity.Value,
			QuantityRemaining = quantity.Value,
			PricePerUnit = pricePerUnit.Value,
			CurrencyCode = currencyCode,
			PurchaseDate = row.ExecutionDate,
			ExchangeRateId = lotExchangeRateId
		};

		await _lotRepository.AddAsync(lot, cancellationToken);

		await UpdatePositionAsync(userId, product.Id, quantity.Value, pricePerUnit.Value, currencyCode, cancellationToken);

		result.TransactionsImported++;
		result.PurchaseLotsCreated++;
	}

	private async Task ProcessSellTransactionAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(row.Isin) || string.IsNullOrWhiteSpace(row.ProductName))
		{
			result.Warnings.Add($"Row {row.RowIndex}: Missing product info for sell transaction: {row.Description}");
			return;
		}

		var product = await _productRepository.GetByIsinAsync(row.Isin, cancellationToken);
		if (product == null)
		{
			result.Errors.Add($"Row {row.RowIndex}: Product not found for sell transaction: {row.Isin}");
			return;
		}

		var (quantity, pricePerUnit) = ParseBuySellDetails(row.Description);

		if (!quantity.HasValue || !pricePerUnit.HasValue)
		{
			result.Warnings.Add($"Row {row.RowIndex}: Could not parse sell details: {row.Description}");
			return;
		}

		var currencyCode = row.ChangeCurrency ?? "EUR";

		int? saleExchangeRateId = null;
		if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			var saleExchangeRate = await _exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, row.ExecutionDate, cancellationToken);
			if (saleExchangeRate == null)
			{
				result.Errors.Add($"Row {row.RowIndex}: Could not obtain exchange rate for {currencyCode} on {row.ExecutionDate:yyyy-MM-dd}");
				return;
			}
			saleExchangeRateId = saleExchangeRate.Id;
		}

		var transaction = new Transaction
		{
			UserId = userId,
			Type = TransactionType.Sell,
			ProductId = product.Id,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			Price = pricePerUnit.Value,
			Quantity = quantity.Value,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId,
			ExchangeRateId = saleExchangeRateId
		};

		transaction = await _transactionRepository.AddAsync(transaction, cancellationToken);

		await AllocateFromLotsAsync(userId, product.Id, transaction.Id, quantity.Value, pricePerUnit.Value, currencyCode, row.ExecutionDate, result, cancellationToken);

		await UpdatePositionAsync(userId, product.Id, -quantity.Value, pricePerUnit.Value, currencyCode, cancellationToken);

		result.TransactionsImported++;
	}

	private async Task ProcessDividendTransactionAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken)
	{
		var product = !string.IsNullOrWhiteSpace(row.Isin) ? await _productRepository.GetByIsinAsync(row.Isin, cancellationToken) : null;

		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		int? exchangeRateId = null;
		if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			var exchangeRate = await _exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, row.ExecutionDate, cancellationToken);
			if (exchangeRate == null)
			{
				result.Errors.Add($"Row {row.RowIndex}: Could not obtain exchange rate for {currencyCode} on {row.ExecutionDate:yyyy-MM-dd}");
				return;
			}
			exchangeRateId = exchangeRate.Id;
		}

		var transaction = new Transaction
		{
			UserId = userId,
			Type = TransactionType.Dividend,
			ProductId = product?.Id,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId,
			ExchangeRateId = exchangeRateId
		};

		await _transactionRepository.AddAsync(transaction, cancellationToken);
		result.TransactionsImported++;
	}

	private async Task ProcessFeeTransactionAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken)
	{
		var product = !string.IsNullOrWhiteSpace(row.Isin) ? await _productRepository.GetByIsinAsync(row.Isin, cancellationToken) : null;

		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		int? exchangeRateId = null;
		if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			var exchangeRate = await _exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, row.ExecutionDate, cancellationToken);
			if (exchangeRate == null)
			{
				result.Errors.Add($"Row {row.RowIndex}: Could not obtain exchange rate for {currencyCode} on {row.ExecutionDate:yyyy-MM-dd}");
				return;
			}
			exchangeRateId = exchangeRate.Id;
		}

		var transaction = new Transaction
		{
			UserId = userId,
			Type = TransactionType.Fee,
			ProductId = product?.Id,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId,
			ExchangeRateId = exchangeRateId
		};

		await _transactionRepository.AddAsync(transaction, cancellationToken);
		result.TransactionsImported++;
	}

	private async Task ProcessInterestTransactionAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken)
	{
		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		var transaction = new Transaction
		{
			UserId = userId,
			Type = TransactionType.Interest,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId
		};

		await _transactionRepository.AddAsync(transaction, cancellationToken);
		result.TransactionsImported++;
	}

	private async Task ProcessFxTransactionAsync(string userId, DegiroCsvRow row, TransactionType type, ImportResult result, CancellationToken cancellationToken)
	{
		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		var transaction = new Transaction
		{
			UserId = userId,
			Type = type,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			FxRate = row.ExchangeRate,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId
		};

		await _transactionRepository.AddAsync(transaction, cancellationToken);
		result.TransactionsImported++;
	}

	private async Task ProcessTransferTransactionAsync(string userId, DegiroCsvRow row, TransactionType type, ImportResult result, CancellationToken cancellationToken)
	{
		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		var transaction = new Transaction
		{
			UserId = userId,
			Type = type,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId
		};

		await _transactionRepository.AddAsync(transaction, cancellationToken);
		result.TransactionsImported++;
	}

	private async Task ProcessFundConversionTransactionAsync(string userId, DegiroCsvRow row, TransactionType type, ImportResult result, CancellationToken cancellationToken)
	{
		// Fund conversion transactions are platform-internal and don't need product linking or lot allocation
		var product = !string.IsNullOrWhiteSpace(row.Isin) ? await _productRepository.GetByIsinAsync(row.Isin, cancellationToken) : null;

		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		var transaction = new Transaction
		{
			UserId = userId,
			Type = type,
			ProductId = product?.Id,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId
		};

		await _transactionRepository.AddAsync(transaction, cancellationToken);
		result.TransactionsImported++;
	}

	private async Task AllocateFromLotsAsync(string userId, int productId, int sellTransactionId, decimal quantityToSell, decimal salePrice, string currencyCode, DateTime saleDate, ImportResult result, CancellationToken cancellationToken)
	{
		var availableLots = await _lotRepository.GetAvailableLotsAsync(userId, productId, cancellationToken);
		var remainingToAllocate = quantityToSell;
		var rowIndex = 0; // Will be updated when we process allocations

		foreach (var lot in availableLots)
		{
			if (remainingToAllocate <= 0)
				break;

			var quantityFromThisLot = Math.Min(remainingToAllocate, lot.QuantityRemaining);

			int? costBasisExchangeRateId = null;
			if (!string.Equals(lot.CurrencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
			{
				var costBasisExchangeRate = await _exchangeRateService.GetTransactionExchangeRateAsync(lot.CurrencyCode, lot.PurchaseDate, cancellationToken);
				if (costBasisExchangeRate == null)
				{
					result.Errors.Add($"Lot from row {lot.Id}: Could not obtain exchange rate for {lot.CurrencyCode} on {lot.PurchaseDate:yyyy-MM-dd}");
					continue;
				}
				costBasisExchangeRateId = costBasisExchangeRate.Id;
			}

			int? saleExchangeRateId = null;
			if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
			{
				var saleExchangeRate = await _exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, saleDate, cancellationToken);
				if (saleExchangeRate == null)
				{
					result.Errors.Add($"Could not obtain exchange rate for {currencyCode} on {saleDate:yyyy-MM-dd}");
					continue;
				}
				saleExchangeRateId = saleExchangeRate.Id;
			}

			var allocation = new LotAllocation
			{
				SellTransactionId = sellTransactionId,
				PurchaseLotId = lot.Id,
				QuantitySold = quantityFromThisLot,
				SalePrice = salePrice,
				CurrencyCode = currencyCode,
				SaleDate = saleDate,
				SaleExchangeRateId = saleExchangeRateId,
				CostBasisExchangeRateId = costBasisExchangeRateId
			};

			await _allocationRepository.AddAsync(allocation, cancellationToken);

			// Update lot remaining quantity
			lot.QuantityRemaining -= quantityFromThisLot;
			await _lotRepository.UpdateAsync(lot, cancellationToken);

			remainingToAllocate -= quantityFromThisLot;
			result.LotAllocationsCreated++;
		}

		if (remainingToAllocate > 0)
		{
			result.Warnings.Add($"Could not fully allocate sale: {remainingToAllocate} units remaining for product {productId}");
		}
	}

	private async Task UpdatePositionAsync(string userId, int productId, decimal quantityChange, decimal price, string currencyCode, CancellationToken cancellationToken)
	{
		var position = await _positionRepository.GetByUserAndProductAsync(userId, productId, cancellationToken);

		if (position == null && quantityChange > 0)
		{
			// Create new position
			position = new Position
			{
				UserId = userId,
				ProductId = productId,
				Quantity = quantityChange,
				AverageCostPrice = price,
				CurrencyCode = currencyCode
			};

			await _positionRepository.AddAsync(position, cancellationToken);
		}
		else if (position != null)
		{
			if (quantityChange > 0)
			{
				// Adding to position - recalculate average cost
				var totalCost = (position.Quantity * position.AverageCostPrice) + (quantityChange * price);
				position.Quantity += quantityChange;
				position.AverageCostPrice = totalCost / position.Quantity;
			}
			else
			{
				// Reducing position
				position.Quantity += quantityChange; // quantityChange is negative
			}

			position.UpdatedAt = DateTime.UtcNow;
			await _positionRepository.UpdateAsync(position, cancellationToken);
		}
	}

	private static TransactionType IdentifyTransactionType(DegiroCsvRow row)
	{
		var description = row.Description.ToLowerInvariant();

		if (description.Contains("konwersja funduszu gotówkowego"))
		{
			if (description.Contains("zakup"))
				return TransactionType.FundConversionBuy;
			if (description.Contains("sprzedaż"))
				return TransactionType.FundConversionSell;
		}

		if (description.Contains("kupno") || description.Contains("purchase"))
			return TransactionType.Buy;

		if (description.Contains("sprzedaż") || description.Contains("sale") || description.Contains("sell"))
			return TransactionType.Sell;

		if (description.Contains("dywidenda") || description.Contains("dividend"))
			return TransactionType.Dividend;

		if (description.Contains("opłata") || description.Contains("fee") || description.Contains("charge"))
			return TransactionType.Fee;

		if (description.Contains("interest income"))
			return TransactionType.Interest;

		if (description == "fx credit")
			return TransactionType.FxCredit;

		if (description == "fx withdrawal")
			return TransactionType.FxWithdrawal;

		if (description.Contains("cash sweep") || description.Contains("flatex euro bankaccount"))
			return TransactionType.Sweep;

		if (description.Contains("transfer from"))
			return TransactionType.DepositTransfer;

		if (description.Contains("transfer to"))
			return TransactionType.WithdrawalTransfer;

		return TransactionType.DepositTransfer; // Default fallback
	}

	private static (decimal? quantity, decimal? pricePerUnit) ParseBuySellDetails(string description)
	{
		// Pattern: "Kupno 39 VanEck Semiconductor UCITS ETF@27,22 EUR (IE00BMC38736)"
		// or: "Sprzedaż 125 ALLEGRO.EU SA@34,5 PLN (LU2237380790)"

		var match = Regex.Match(description, @"(\d+)\s+.*?@([\d,\.]+)", RegexOptions.IgnoreCase);

		if (match.Success)
		{
			var quantityStr = match.Groups[1].Value;
			var priceStr = match.Groups[2].Value.Replace(",", ".");

			if (decimal.TryParse(quantityStr, out var quantity) &&
				decimal.TryParse(priceStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
			{
				return (quantity, price);
			}
		}

		return (null, null);
	}

	private static List<DegiroCsvRow> ParseCsv(Stream stream)
	{
		var rows = new List<DegiroCsvRow>();
		using var reader = new StreamReader(stream);

		// Skip header
		reader.ReadLine();
		var rowIndex = 2; // Start at 2 because row 1 is the header

		while (!reader.EndOfStream)
		{
			var line = reader.ReadLine();
			if (string.IsNullOrWhiteSpace(line))
			{
				rowIndex++;
				continue;
			}

			var values = ParseCsvLine(line);
			if (values.Length < 12)
			{
				rowIndex++;
				continue;
			}

			var row = new DegiroCsvRow
			{
				RowIndex = rowIndex,
				TransactionDateTime = ParseDateTime(values[0], values[1]),
				ExecutionDate = ParseDate(values[2]),
				ProductName = string.IsNullOrWhiteSpace(values[3]) ? null : values[3],
				Isin = string.IsNullOrWhiteSpace(values[4]) ? null : values[4],
				Description = values[5],
				ExchangeRate = ParseDecimal(values[6]),
				ChangeCurrency = string.IsNullOrWhiteSpace(values[7]) ? null : values[7],
				ChangeAmount = ParseDecimal(values[8]),
				BalanceCurrency = string.IsNullOrWhiteSpace(values[9]) ? null : values[9],
				BalanceAmount = ParseDecimal(values[10]),
				OrderId = string.IsNullOrWhiteSpace(values[11]) ? null : values[11]
			};

			rows.Add(row);
			rowIndex++;
		}

		return rows;
	}

	private static string[] ParseCsvLine(string line)
	{
		var values = new List<string>();
		var current = new System.Text.StringBuilder();
		var inQuotes = false;

		for (int i = 0; i < line.Length; i++)
		{
			var c = line[i];

			if (c == '"')
			{
				inQuotes = !inQuotes;
			}
			else if (c == ',' && !inQuotes)
			{
				values.Add(current.ToString());
				current.Clear();
			}
			else
			{
				current.Append(c);
			}
		}

		values.Add(current.ToString());
		return values.ToArray();
	}

	private static DateTime ParseDateTime(string dateStr, string timeStr)
	{
		var date = ParseDate(dateStr);
		if (TimeSpan.TryParse(timeStr, out var time))
		{
			return DateTime.SpecifyKind(date.Add(time), DateTimeKind.Utc);
		}
		return DateTime.SpecifyKind(date, DateTimeKind.Utc);
	}

	private static DateTime ParseDate(string dateStr)
	{
		if (DateTime.TryParseExact(dateStr, "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
		{
			return DateTime.SpecifyKind(date, DateTimeKind.Utc);
		}
		return DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
	}

	private static decimal? ParseDecimal(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
			return null;

		// Handle European number format (comma as decimal separator)
		value = value.Replace(" ", "").Replace(",", ".");

		if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}

		return null;
	}
}

public class DegiroCsvRow
{
    public int RowIndex { get; set; } // 1-based row number in the CSV file (including header)
    public DateTime TransactionDateTime { get; set; }
    public DateTime ExecutionDate { get; set; }
    public string? ProductName { get; set; }
    public string? Isin { get; set; }
    public string Description { get; set; } = null!;
    public decimal? ExchangeRate { get; set; }
    public string? ChangeCurrency { get; set; }
    public decimal? ChangeAmount { get; set; }
    public string? BalanceCurrency { get; set; }
    public decimal? BalanceAmount { get; set; }
    public string? OrderId { get; set; }
}

public class ImportResult
{
	public int TransactionsImported { get; set; }
	public int PurchaseLotsCreated { get; set; }
	public int LotAllocationsCreated { get; set; }
	public List<string> Warnings { get; set; } = new();
	public List<string> Errors { get; set; } = new();
}
