namespace WaAccount.Investments.Extensions;

public static class NormalizationExtensions
{
    /// <summary>Treats a date without a kind as UTC and converts any other date to UTC.</summary>
    public static DateTime AsUtc(this DateTime value) => value.Kind == DateTimeKind.Unspecified
        ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
        : value.ToUniversalTime();

    /// <summary>Trims the text and turns blank text into <c>null</c>.</summary>
    public static string? TrimToNull(this string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
