using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Timers;

/// <summary>[S-21511] A stretch of a figure: its digits, or the unit beside them (the digits' step's own smaller one, in the secondary role).</summary>
public readonly record struct TimeRun(string Text, bool Unit);

/// <summary>
/// [S-21511] The figure of a time widget, cut from one whole translated sentence ("6:45 AM", "3d 5h", "2 days ago"): what holds a digit
/// is the figure, the letters and words round it its unit, wherever the language puts them. Digits stand on the step, units on the smaller one,
/// a narrow space where the sentence has one after the digits and a whole one before the next. Pure.
/// </summary>
public static class TimeFigure
{
    /// <summary>The space between digits and their unit.</summary>
    public const char Narrow = '\u2009';

    /// <summary>The space before the next digits; it does not break and is measured at an end too.</summary>
    public const char Space = '\u00A0';

    /// <summary>The runs of <paramref name="sentence"/>, in its order; one with no digit at all is one figure ("Now").</summary>
    public static IReadOnlyList<TimeRun> Runs(string? sentence)
    {
        var words = string.Join(Space, (sentence ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (!words.Any(char.IsDigit))
        {
            return words.Length == 0 ? [] : [new TimeRun(words, false)];
        }

        var runs = new List<TimeRun>();
        for (var at = 0; at < words.Length;)
        {
            var figure = Figure(words, at);
            var end = at + figure;
            while (figure == 0 && end < words.Length && Figure(words, end) == 0)
            {
                end++;
            }

            var text = words[at..end];
            runs.Add(figure > 0 ? new TimeRun(text, false) : new TimeRun(runs.Count > 0 && text[0] == Space && text.Length > 1 ? Narrow + text[1..] : text, true));
            at = end;
        }

        return runs;
    }

    /// <summary>How long the digits are that start at <paramref name="at"/>, with a sign before them and what stands between two of them (6:45, 88:88.8, −2); 0: none.</summary>
    private static int Figure(string text, int at)
    {
        var end = at;
        if (text[end] is '-' or '\u2212' && end + 1 < text.Length)
        {
            end++;
        }

        if (!char.IsDigit(text[end]))
        {
            return 0;
        }

        while (end < text.Length && (char.IsDigit(text[end]) || (text[end] is ':' or '.' or ',' or '\u066B' && end + 1 < text.Length && char.IsDigit(text[end + 1]))))
        {
            end++;
        }

        return end - at;
    }
}
