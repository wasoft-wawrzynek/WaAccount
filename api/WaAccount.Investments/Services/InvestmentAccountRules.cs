using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Services;

public static class InvestmentAccountRules
{
    public static string NormalizeName(string? value)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new InvalidOperationException("Account name is required.");
        }

        return normalized;
    }

    public static string NormalizeCurrencyCode(string? value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (normalized.Length != 3)
        {
            throw new InvalidOperationException("CurrencyCode must be a 3-letter ISO code.");
        }

        return normalized;
    }

    public static string NormalizePurpose(string? value)
    {
        return value?.Trim() ?? string.Empty;
    }

    public static InvestmentAccountKind ParseKind(string? value)
    {
        if (!Enum.TryParse<InvestmentAccountKind>(value, true, out var parsed))
        {
            throw new InvalidOperationException($"Unsupported account kind '{value}'.");
        }

        return parsed;
    }

    public static InvestmentAccountLiquidity ParseLiquidity(string? value)
    {
        if (!Enum.TryParse<InvestmentAccountLiquidity>(value, true, out var parsed))
        {
            throw new InvalidOperationException($"Unsupported account liquidity '{value}'.");
        }

        return parsed;
    }
}
