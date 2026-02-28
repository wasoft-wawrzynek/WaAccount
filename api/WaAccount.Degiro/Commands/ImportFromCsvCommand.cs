using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MediatR;
using WaAccount.Degiro.Database.Exceptions;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services.Import;
using WaAccount.Degiro.Services.TransactionProcessors;

namespace WaAccount.Degiro.Commands;

public record ImportFromCsvCommand(
	string? UserId,
	string? UserEmail,
	string? IdentityProvider,
	Stream CsvStream,
	IProgress<ImportProgressUpdate>? Progress = null) : IRequest<ImportResult>;

public class ImportFromCsvCommandHandler(IUserRepository userRepository, ITransactionRepository transactionRepository, ITransactionProcessorFactory processorFactory) : IRequestHandler<ImportFromCsvCommand, ImportResult>
{
	public async Task<ImportResult> Handle(ImportFromCsvCommand request, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(request.UserId))
		{
			throw new InvalidOperationException("User id is required for import.");
		}

		var result = new ImportResult();
		var userEmail = request.UserEmail ?? string.Empty;
		var identityProvider = request.IdentityProvider ?? string.Empty;

		await EnsureUserExistsAsync(request.UserId, userEmail, identityProvider, cancellationToken);
		var rows = ParseCsv(request.CsvStream);

		var sortedRows = rows.OrderBy(r => r.ExecutionDate).ThenBy(r => r.TransactionDateTime).ToList();
		foreach (var row in sortedRows)
		{
			var transactionType = IdentifyTransactionType(row);
			row.ImportKey = BuildImportKey(transactionType, row);
		}

		var existingImportKeys = await transactionRepository.GetExistingImportKeysAsync(
			request.UserId,
			sortedRows.Select(r => r.ImportKey).Distinct(StringComparer.Ordinal).ToList(),
			cancellationToken);

		var fileImportKeys = new HashSet<string>(StringComparer.Ordinal);

		request.Progress?.Report(new ImportProgressUpdate(0, sortedRows.Count));
		var processedRows = 0;

		foreach (var row in sortedRows)
		{
			if (!fileImportKeys.Add(row.ImportKey))
			{
				result.DuplicatesSkipped++;
				result.Warnings.Add($"Row {row.RowIndex}: Skipped duplicate row within file (ImportKey: {row.ImportKey}).");
				processedRows++;
				request.Progress?.Report(new ImportProgressUpdate(processedRows, sortedRows.Count));
				continue;
			}

			if (existingImportKeys.Contains(row.ImportKey))
			{
				result.DuplicatesSkipped++;
				result.Warnings.Add($"Row {row.RowIndex}: Skipped already imported transaction.");
				processedRows++;
				request.Progress?.Report(new ImportProgressUpdate(processedRows, sortedRows.Count));
				continue;
			}

			try
			{
				await ProcessRowAsync(request.UserId, row, result, cancellationToken);
				existingImportKeys.Add(row.ImportKey);
			}
			catch (DuplicateTransactionException)
			{
				result.DuplicatesSkipped++;
				result.Warnings.Add($"Row {row.RowIndex}: Skipped already imported transaction.");
				existingImportKeys.Add(row.ImportKey);
			}
			catch (Exception ex)
			{
				result.Errors.Add($"Row {row.RowIndex}: Error processing transaction (Date: {row.ExecutionDate:yyyy-MM-dd}, Description: {row.Description}): {ex.Message}");
			}

			processedRows++;
			request.Progress?.Report(new ImportProgressUpdate(processedRows, sortedRows.Count));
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
			return TransactionType.Purchase;

		if (description.Contains("sprzedaż") || description.Contains("sale") || description.Contains("sell"))
			return TransactionType.Sale;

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

		for (var i = 0; i < line.Length; i++)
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

	private static string BuildImportKey(TransactionType transactionType, DegiroCsvRow row)
	{
		var normalizedDescription = NormalizeText(row.Description);
		var normalizedIsin = NormalizeText(row.Isin);
		var normalizedProductName = NormalizeText(row.ProductName);
		var normalizedOrderId = NormalizeText(row.OrderId);
		var normalizedChangeCurrency = NormalizeText(row.ChangeCurrency);
		var normalizedBalanceCurrency = NormalizeText(row.BalanceCurrency);

		var rawKey = string.Join("|",
			transactionType,
			row.TransactionDateTime.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
			row.ExecutionDate.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
			normalizedIsin,
			normalizedProductName,
			normalizedDescription,
			normalizedOrderId,
			normalizedChangeCurrency,
			FormatDecimal(row.ChangeAmount),
			normalizedBalanceCurrency,
			FormatDecimal(row.BalanceAmount),
			FormatDecimal(row.ExchangeRate));

		var bytes = Encoding.UTF8.GetBytes(rawKey);
		var hash = SHA256.HashData(bytes);
		return Convert.ToHexString(hash);
	}

	private static string NormalizeText(string? value)
	{
		return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
	}

	private static string FormatDecimal(decimal? value)
	{
		return value?.ToString("0.############################", CultureInfo.InvariantCulture) ?? string.Empty;
	}

	private static decimal? ParseDecimal(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}

		value = value.Replace(" ", string.Empty).Replace(",", ".");

		if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}

		return null;
	}
}
