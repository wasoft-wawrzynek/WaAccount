using System.Globalization;

namespace WaAccount.Invoices.Helpers;

internal static class AmountInWordsHelper
{
    private static readonly string[] Units =
    [
        string.Empty,
        "jeden",
        "dwa",
        "trzy",
        "cztery",
        "pięć",
        "sześć",
        "siedem",
        "osiem",
        "dziewięć"
    ];

    private static readonly string[] Teens =
    [
        "dziesięć",
        "jedenaście",
        "dwanaście",
        "trzynaście",
        "czternaście",
        "piętnaście",
        "szesnaście",
        "siedemnaście",
        "osiemnaście",
        "dziewiętnaście"
    ];

    private static readonly string[] Tens =
    [
        string.Empty,
        "dziesięć",
        "dwadzieścia",
        "trzydzieści",
        "czterdzieści",
        "pięćdziesiąt",
        "sześćdziesiąt",
        "siedemdziesiąt",
        "osiemdziesiąt",
        "dziewięćdziesiąt"
    ];

    private static readonly string[] Hundreds =
    [
        string.Empty,
        "sto",
        "dwieście",
        "trzysta",
        "czterysta",
        "pięćset",
        "sześćset",
        "siedemset",
        "osiemset",
        "dziewięćset"
    ];

    private static readonly (string Singular, string Paucal, string Plural)[] GroupForms =
    [
        (string.Empty, string.Empty, string.Empty),
        ("tysiąc", "tysiące", "tysięcy"),
        ("milion", "miliony", "milionów"),
        ("miliard", "miliardy", "miliardów"),
        ("bilion", "biliony", "bilionów"),
        ("biliard", "biliardy", "biliardów")
    ];

    public static string ToPolishZlotyInWords(double amount)
    {
        if (double.IsNaN(amount) || double.IsInfinity(amount))
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be a finite number.");
        }

        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount cannot be negative.");
        }

        var normalizedInput = amount.ToString("0.###############################", CultureInfo.InvariantCulture);
        var decimalAmount = decimal.Parse(normalizedInput, CultureInfo.InvariantCulture);
        var roundedAmount = decimal.Round(decimalAmount, 2, MidpointRounding.AwayFromZero);
        var normalized = roundedAmount.ToString("0.00", CultureInfo.InvariantCulture);
        var split = normalized.Split('.');

        var wholePart = long.Parse(split[0], CultureInfo.InvariantCulture);
        var fractionalPart = int.Parse(split[1], CultureInfo.InvariantCulture);

        var wholePartWords = ConvertWholeNumberToWords(wholePart);
        var currencyForm = SelectNounForm(wholePart, "złoty", "złote", "złotych");

        return $"{wholePartWords} {currencyForm} {fractionalPart:00}/100";
    }

    private static string ConvertWholeNumberToWords(long value)
    {
        if (value == 0)
        {
            return "zero";
        }

        var chunks = new List<string>();
        var groupIndex = 0;
        var remaining = value;

        while (remaining > 0)
        {
            var groupValue = (int)(remaining % 1000);
            if (groupValue > 0)
            {
                if (groupIndex >= GroupForms.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "Amount is too large to convert to words.");
                }

                if (groupIndex == 0)
                {
                    chunks.Add(ConvertThreeDigits(groupValue));
                }
                else if (groupIndex == 1 && groupValue == 1)
                {
                    chunks.Add(GroupForms[groupIndex].Singular);
                }
                else
                {
                    var groupWords = ConvertThreeDigits(groupValue);
                    var groupName = SelectNounForm(groupValue,
                        GroupForms[groupIndex].Singular,
                        GroupForms[groupIndex].Paucal,
                        GroupForms[groupIndex].Plural);

                    chunks.Add($"{groupWords} {groupName}");
                }
            }

            remaining /= 1000;
            groupIndex++;
        }

        chunks.Reverse();
        return string.Join(" ", chunks);
    }

    private static string ConvertThreeDigits(int value)
    {
        var words = new List<string>();

        var hundreds = value / 100;
        if (hundreds > 0)
        {
            words.Add(Hundreds[hundreds]);
        }

        var tensAndUnits = value % 100;
        if (tensAndUnits is >= 10 and <= 19)
        {
            words.Add(Teens[tensAndUnits - 10]);
            return string.Join(" ", words);
        }

        var tens = tensAndUnits / 10;
        if (tens > 0)
        {
            words.Add(Tens[tens]);
        }

        var units = tensAndUnits % 10;
        if (units > 0)
        {
            words.Add(Units[units]);
        }

        return string.Join(" ", words);
    }

    private static string SelectNounForm(long value, string singular, string paucal, string plural)
    {
        var absValue = Math.Abs(value);
        var lastTwo = absValue % 100;
        var last = absValue % 10;

        if (lastTwo is >= 11 and <= 14)
        {
            return plural;
        }

        return last switch
        {
            1 => singular,
            2 or 3 or 4 => paucal,
            _ => plural
        };
    }
}