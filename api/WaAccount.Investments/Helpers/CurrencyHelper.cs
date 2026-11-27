namespace WaAccount.Investments.Helpers;

public static class CurrencyHelper
{
    /// <summary>
    /// Stored currency codes are always upper-case ISO codes (they are a foreign key to the seeded Currencies table),
    /// so they can be compared directly.
    /// </summary>
    public const string MainCurrencyCode = "PLN";
}
