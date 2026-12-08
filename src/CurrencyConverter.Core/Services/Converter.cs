using System.Globalization;
using System.Text.RegularExpressions;

namespace CurrencyConverter.Services;

/// <summary>Pure helpers for parsing input and doing the math (no network).</summary>
public static partial class Converter
{
    [GeneratedRegex("^[A-Za-z]{3}$")]
    private static partial Regex CodeRegex();

    public static decimal Apply(decimal amount, decimal rate) =>
        Math.Round(amount * rate, 2, MidpointRounding.AwayFromZero);

    public static bool IsValidCode(string? code) => code is not null && CodeRegex().IsMatch(code.Trim());

    public static bool TryParseAmount(string? input, out decimal amount)
    {
        amount = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;
        var cleaned = input.Replace(",", "").Trim();
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out amount) && amount >= 0;
    }
}
