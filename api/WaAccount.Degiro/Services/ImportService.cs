using System.Globalization;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Services.TransactionProcessors;

namespace WaAccount.Degiro.Services;

public interface IImportService
{
	Task<ImportResult> ImportFromCsvAsync(string userId, string userEmail, string identityProvider, Stream csvStream, CancellationToken cancellationToken = default);
}

public class ImportService(IUserRepository userRepository, ITransactionProcessorFactory processorFactory) : IImportService
{
	public async Task<ImportResult> ImportFromCsvAsync(string userId, string userEmail, string identityProvider, Stream csvStream, CancellationToken cancellationToken = default)
	{
		var result = new ImportResult();

		await EnsureUserExistsAsync(userId, userEmail, identityProvider, cancellationToken);
		var rows = ParseCsv(csvStream);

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
		var user = await userRepository.GetByIdAsync(userId, cancellationToken);
		if (user == null)
		{
			await userRepository.AddAsync(userId, userEmail, identityProvider, cancellationToken);
		}
	}

	private async Task ProcessRowAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken)
	{
		var transactionType = IdentifyTransactionType(row);
		var processor = processorFactory.GetProcessor(transactionType);

		if (processor != null)
		{
			await processor.ProcessAsync(userId, row, result, cancellationToken);
		}
		else
		{
			result.Warnings.Add($"Unknown transaction type for row {row.RowIndex}: {row.Description}");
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

		return TransactionType.DepositTransfer;
	}

	private static List<DegiroCsvRow> ParseCsv(Stream stream)
	{
		var rows = new List<DegiroCsvRow>();
		using var reader = new StreamReader(stream);

		reader.ReadLine();
		var rowIndex = 2;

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
	public int RowIndex { get; set; }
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
