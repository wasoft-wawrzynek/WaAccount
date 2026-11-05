namespace WaAccount.Investments.Helpers;

public static class InvestmentsCurrency
{
    public const string MainCurrencyCode = "PLN";

    public static string NormalizeCurrencyCode(string? currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            return MainCurrencyCode;
        }

        return currencyCode.Trim().ToUpperInvariant();
    }

    public static bool IsMainCurrencyCode(string? currencyCode)
    {
        return string.Equals(
            NormalizeCurrencyCode(currencyCode),
            MainCurrencyCode,
            StringComparison.OrdinalIgnoreCase);
    }

    public static bool HaveSameCurrencyCodes(string? leftCurrencyCode, string? rightCurrencyCode)
    {
        return string.Equals(
            NormalizeCurrencyCode(leftCurrencyCode),
            NormalizeCurrencyCode(rightCurrencyCode),
            StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsMainCurrencyAccount(
        int accountId,
        IReadOnlyDictionary<int, string>? accountCurrenciesById)
    {
        if (accountCurrenciesById is null || !accountCurrenciesById.TryGetValue(accountId, out var currencyCode))
        {
            return true;
        }

        return IsMainCurrencyCode(currencyCode);
    }
}
