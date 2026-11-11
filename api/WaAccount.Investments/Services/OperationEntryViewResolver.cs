using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Helpers;

namespace WaAccount.Investments.Services;

internal sealed record OperationEntryView(
    int? SourceAccountId,
    int? DestinationAccountId,
    decimal Amount,
    decimal? DestinationAmount);

internal static class OperationEntryViewResolver
{
    public static OperationEntryView Resolve(Operation operation, IReadOnlyDictionary<int, string>? accountCurrenciesById = null)
    {
        var internalEntries = operation.InternalOperationEntries
            .OrderBy(item => item.Id)
            .ToList();

        if (internalEntries.Count == 0)
        {
            throw new InvalidOperationException($"Operation {operation.Id} has no internal entries.");
        }

        return operation.Type switch
        {
            OperationType.ExternalFlow => ResolveExternalFlow(operation, internalEntries, accountCurrenciesById),
            OperationType.IncomeCredit => ResolveSingleDestination(internalEntries),
            OperationType.LoanInterestAccrual => ResolveSingleDestination(internalEntries),
            OperationType.MarketValuationAdjustment => ResolveMarketAdjustment(internalEntries),
            OperationType.Transfer => ResolveTransfer(internalEntries, accountCurrenciesById),
            _ => throw new InvalidOperationException($"Unsupported operation type '{operation.Type}'.")
        };
    }

    private static OperationEntryView ResolveExternalFlow(
        Operation operation,
        List<InternalOperationEntry> internalEntries,
        IReadOnlyDictionary<int, string>? accountCurrenciesById)
    {
        if (operation.ExternalOperationEntries.Count != 1)
        {
            throw new InvalidOperationException("External flow operation must contain exactly one external entry.");
        }

        var externalEntry = operation.ExternalOperationEntries.Single();
        if (externalEntry.Amount == 0)
        {
            throw new InvalidOperationException("External flow amount must be non-zero.");
        }

        var externalMagnitude = Math.Abs(externalEntry.Amount);

        if (externalEntry.Amount > 0)
        {
            var destinationEntry = internalEntries
                .Where(item => item.Amount > 0)
                .OrderBy(item => item.Id)
                .FirstOrDefault()
                ?? throw new InvalidOperationException("External inflow must contain a positive internal entry.");

            return new OperationEntryView(
                SourceAccountId: null,
                DestinationAccountId: destinationEntry.AccountId,
                Amount: externalMagnitude,
                DestinationAmount: ResolveExternalFlowDestinationAmount(externalMagnitude, destinationEntry, accountCurrenciesById));
        }

        var sourceEntry = internalEntries
            .Where(item => item.Amount < 0)
            .OrderBy(item => item.Id)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("External outflow must contain a negative internal entry.");

        return new OperationEntryView(
            SourceAccountId: sourceEntry.AccountId,
            DestinationAccountId: null,
            Amount: externalMagnitude,
            DestinationAmount: ResolveExternalFlowDestinationAmount(externalMagnitude, sourceEntry, accountCurrenciesById));
    }

    private static OperationEntryView ResolveSingleDestination(List<InternalOperationEntry> entries)
    {
        if (entries.Count != 1)
        {
            throw new InvalidOperationException("Operation must contain exactly one entry.");
        }

        var entry = entries[0];
        if (entry.Amount <= 0)
        {
            throw new InvalidOperationException("Operation entry amount must be greater than 0.");
        }

        return new OperationEntryView(
            SourceAccountId: null,
            DestinationAccountId: entry.AccountId,
            Amount: entry.Amount,
            DestinationAmount: null);
    }

    private static OperationEntryView ResolveMarketAdjustment(List<InternalOperationEntry> entries)
    {
        if (entries.Count != 1)
        {
            throw new InvalidOperationException("Market valuation adjustment must contain exactly one entry.");
        }

        var entry = entries[0];
        return new OperationEntryView(
            SourceAccountId: null,
            DestinationAccountId: entry.AccountId,
            Amount: entry.Amount,
            DestinationAmount: null);
    }

    private static OperationEntryView ResolveTransfer(List<InternalOperationEntry> entries, IReadOnlyDictionary<int, string>? accountCurrenciesById)
    {
        if (entries.Count < 2)
        {
            throw new InvalidOperationException("Operation must contain at least two entries.");
        }

        var sourceEntry = entries
            .Where(item => item.Amount < 0)
            .OrderBy(item => item.Id)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("Operation must contain a source entry.");

        var destinationEntry = entries
            .Where(item => item.Amount > 0)
            .OrderBy(item => item.Id)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("Operation must contain a destination entry.");

        var amount = -sourceEntry.Amount;
        var destinationAmount = ResolveDestinationAmount(sourceEntry, destinationEntry, accountCurrenciesById);

        return new OperationEntryView(
            SourceAccountId: sourceEntry.AccountId,
            DestinationAccountId: destinationEntry.AccountId,
            Amount: amount,
            DestinationAmount: destinationAmount);
    }

    private static decimal? ResolveExternalFlowDestinationAmount(
        decimal externalMagnitude,
        InternalOperationEntry internalEntry,
        IReadOnlyDictionary<int, string>? accountCurrenciesById)
    {
        var internalMagnitude = Math.Abs(internalEntry.Amount);

        if (accountCurrenciesById is null ||
            !accountCurrenciesById.TryGetValue(internalEntry.AccountId, out var currencyCode))
        {
            return internalMagnitude == externalMagnitude ? null : internalMagnitude;
        }

        return InvestmentsCurrency.IsMainCurrencyCode(currencyCode)
            ? null
            : internalMagnitude;
    }

    private static decimal? ResolveDestinationAmount(
        InternalOperationEntry sourceEntry,
        InternalOperationEntry destinationEntry,
        IReadOnlyDictionary<int, string>? accountCurrenciesById)
    {
        var sourceAmount = -sourceEntry.Amount;
        var destinationAmount = destinationEntry.Amount;

        if (accountCurrenciesById is null)
        {
            return destinationAmount == sourceAmount ? null : destinationAmount;
        }

        if (!accountCurrenciesById.TryGetValue(sourceEntry.AccountId, out var sourceCurrencyCode) ||
            !accountCurrenciesById.TryGetValue(destinationEntry.AccountId, out var destinationCurrencyCode))
        {
            return destinationAmount == sourceAmount ? null : destinationAmount;
        }

        var sameCurrency = InvestmentsCurrency.HaveSameCurrencyCodes(sourceCurrencyCode, destinationCurrencyCode);
        if (sameCurrency)
        {
            return null;
        }

        return destinationAmount;
    }
}
