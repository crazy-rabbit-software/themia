namespace Themia.Core.Settings;

/// <summary>[S-20122] One stop of a row of amounts: its words ("Every 30 minutes") and what standing on it does.</summary>
public sealed record SettingsStop(string Key, string Text, Action Pick);

/// <summary>
/// [S-20122] An amount picked from an ordered row of them, each a number with a unit (every 15 minutes, 30 minutes, an
/// hour; 24 hours, 7 days; 25 %): a slider whose stops are the values, the chosen one's words at the row's end (owner,
/// 2026-12-22: "these should be sliders with the steps, for example with the different values, because it is a value that
/// you change"). Named levels without a number (Compact, Small, Two) are a <see cref="SettingsChoice"/>.
/// </summary>
public sealed record SettingsSteps(string Key, string Text, string? Glyph, IReadOnlyList<SettingsStop> Stops, int At) : SettingsLine(Key)
{
    /// <summary>[S-11751] What it says at its end in place of the chosen stop's words (Mixed); null for that.</summary>
    public string? ValueText { get; init; }

    /// <summary>What it says at its end: the chosen stop's words.</summary>
    public string? Value => ValueText ?? (At >= 0 && At < Stops.Count ? Stops[At].Text : null);

    /// <summary>
    /// The line over <paramref name="options"/>, in their order; <paramref name="set"/> stores the one picked, never the one
    /// that holds. A <paramref name="current"/> that is none of them stands at the stop <see cref="Nearest{T}"/> finds.
    /// </summary>
    public static SettingsSteps Of<T>(string key, string text, string? glyph, IReadOnlyList<(T Value, string Text)> options, T current, Action<T> set)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(set);
        if (options.Count == 0)
        {
            throw new ArgumentException("a row of steps needs a stop", nameof(options));
        }

        var stops = new List<SettingsStop>(options.Count);
        foreach (var (value, label) in options)
        {
            var holds = EqualityComparer<T>.Default.Equals(value, current);
            stops.Add(new SettingsStop(key + "/" + label, label, () =>
            {
                if (!holds)
                {
                    set(value);
                }
            }));
        }

        return new SettingsSteps(key, text, glyph, stops, Nearest([.. options.Select(o => o.Value)], current));
    }

    /// <summary>
    /// Where <paramref name="value"/> stands among <paramref name="stops"/> (least first): at its own stop, else at the last
    /// one it reaches, the first where it reaches none.
    /// </summary>
    public static int Nearest<T>(IReadOnlyList<T> stops, T value)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(stops);
        var at = 0;
        for (var i = 0; i < stops.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(stops[i], value))
            {
                return i;
            }

            if (Comparer<T>.Default.Compare(stops[i], value) <= 0)
            {
                at = i;
            }
        }

        return at;
    }
}
