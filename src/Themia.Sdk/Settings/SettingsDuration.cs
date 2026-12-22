using System.Globalization;
using Themia.Core.Localization;

namespace Themia.Core.Settings;

/// <summary>[S-20125] The unit a length of time is counted in.</summary>
public enum DurationUnit
{
    Seconds,
    Minutes,
}

/// <summary>
/// [S-20125] A length of time the user types freely (a focus session, a timer), a number and its unit as one input: the
/// number box, its value written with its unit ("45 min", "1h 30m"), what is typed read with or without one. A length picked
/// from a few is a <see cref="SettingsSteps"/>. Counted in <see cref="Unit"/>.
/// </summary>
public sealed record SettingsDuration(string Key, string Text, string? Glyph, int Value, int Min, int Max, int Step, DurationUnit Unit, Action<int> Set) : SettingsLine(Key)
{
    /// <summary>[S-11751] What it says in place of its value (Mixed); null for that.</summary>
    public string? ValueText { get; init; }

    /// <summary>What it says at its end.</summary>
    public string Shown => ValueText ?? DurationEntry.Format(Value, Unit);
}

/// <summary>[S-20125] A length of time written and read with its unit. Pure.</summary>
public static class DurationEntry
{
    /// <summary>"45 min", "1h 30m" from an hour on; "45 s", in minutes where it is whole ones.</summary>
    public static string Format(double value, DurationUnit unit)
    {
        var count = (int)Math.Round(value);
        if (unit == DurationUnit.Seconds && (count < 60 || count % 60 != 0))
        {
            return Str.WidgetsB_Units_Seconds.Format(("value", count));
        }

        var minutes = unit == DurationUnit.Seconds ? count / 60 : count;
        return minutes < 60
            ? Str.Panels_Focus_Minutes.Format(("minutes", minutes))
            : Str.WidgetsB_Units_HoursMinutes.Format(("hours", minutes / 60), ("minutes", minutes % 60));
    }

    /// <summary>
    /// What <paramref name="typed"/> comes to in <paramref name="unit"/>: a number alone counts in it ("90"), one with a unit in
    /// its own ("90 min", "1.5 h", "1 h 30 min", "45 s", "1:30" hours and minutes, or minutes and seconds in seconds). Null
    /// where it does not read whole.
    /// </summary>
    public static double? Read(string? typed, DurationUnit unit)
    {
        var text = (typed ?? string.Empty).Trim().ToLowerInvariant().Replace(',', '.');
        if (text.Length == 0)
        {
            return null;
        }

        var per = unit == DurationUnit.Seconds ? 1.0 : 60.0;
        if (text.Split(':') is { Length: 2 } parts)
        {
            return Whole(parts[0]) is { } large && parts[1].Length == 2 && Whole(parts[1]) is { } small and < 60 ? (large * 60) + small : null;
        }

        double seconds = 0;
        var read = false;
        var at = 0;
        while (at < text.Length)
        {
            var from = at;
            while (at < text.Length && (char.IsAsciiDigit(text[at]) || text[at] == '.'))
            {
                at++;
            }

            if (!double.TryParse(text[from..at], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
            {
                return null;
            }

            while (at < text.Length && char.IsWhiteSpace(text[at]))
            {
                at++;
            }

            var word = at;
            while (at < text.Length && !char.IsAsciiDigit(text[at]) && !char.IsWhiteSpace(text[at]))
            {
                at++;
            }

            var size = Size(text[word..at], per, alone: !read && at == text.Length);
            if (size is not { } each)
            {
                return null;
            }

            seconds += number * each;
            read = true;
            while (at < text.Length && char.IsWhiteSpace(text[at]))
            {
                at++;
            }
        }

        return seconds / per;
    }

    private static int? Whole(string text) => int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;

    /// <summary>A unit's seconds: h, m, s by their first letter, no word the field's own where it is the only one; [S-1107] or the word the language in use writes it with.</summary>
    private static double? Size(string word, double own, bool alone)
    {
        if (word.Length == 0)
        {
            return alone ? own : null;
        }

        if (word == UnitWord(Str.Panels_Focus_Minutes.Format(("minutes", 0))))
        {
            return 60;
        }

        if (word == UnitWord(Str.WidgetsB_Units_Seconds.Format(("value", 0))))
        {
            return 1;
        }

        return word[0] switch
        {
            'h' => 3600,
            'm' => 60,
            's' => 1,
            _ => null,
        };
    }

    private static string UnitWord(string written) => written.Replace("0", string.Empty, StringComparison.Ordinal).Trim().ToLowerInvariant();
}
