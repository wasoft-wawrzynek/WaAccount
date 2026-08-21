using System;

namespace WaAccount.Common.Extensions;

public static class DecimalExtensions
{
    public static decimal RoundToTens(this decimal value)
    {
        return Math.Round(value / 10m, MidpointRounding.AwayFromZero) * 10m;
    }

    public static decimal? RoundToTens(this decimal? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return RoundToTens(value.Value);
    }
}