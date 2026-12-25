using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.RainNextHour;

/// <summary>[S-21201] [S-21202] The next two hours of rain as the meters' facts: when it starts or stops in the title bar, a bar a quarter of an hour under it. Pure.</summary>
public static class RainFacts
{
    /// <summary>The scale's top in a quarter of an hour: 3 mm an hour, so a drizzle never draws as a downpour. Only heavier rain raises it.</summary>
    public const double Top = 0.75;

    public static IReadOnlyList<string> Titles(Locale locale) => [RainNextHourStr.Rain_Word.Text(locale)];

    /// <param name="stale">Since when an old nowcast holds; null: it is a new one.</param>
    public static MeterFacts Of(Locale locale, RainOutlook outlook, TimeOnly? stale = null)
    {
        ArgumentNullException.ThrowIfNull(outlook);
        var title = Titles(locale)[0];
        var figure = Figure(locale, outlook);
        return new MeterFacts(title, figure)
        {
            Role = stale is null ? ColourRole.TextPrimary : ColourRole.TextTertiary,
            Picture = Bars(outlook),
            Stale = stale is { } at ? AnswerSay.From(locale, at) : null,
            StaleShort = stale is { } then ? LocaleFormat.Time(locale, then) : string.Empty,
            Tooltip = $"{title}: {figure.Value}",
        };
    }

    /// <summary>What it comes to, and in the least room the span or the one word. Every one keeps the room of the longest span there can be.</summary>
    private static MeterWord Figure(Locale locale, RainOutlook outlook)
    {
        var window = RainRules.Step * RainRules.WindowSteps;
        var held = HeldTime.Length(locale, window);
        MeterWord Said(RainNextHourStr words, TimeSpan span)
        {
            var length = Formatting.Duration(locale, span);
            return new(words.Format(locale, ("span", length)), Least: length, Held: words.Format(locale, ("span", held))) { LeastHeld = held };
        }

        return outlook.Headline switch
        {
            RainHeadline.StopsIn => Said(RainNextHourStr.Rain_StopsIn, TimeSpan.FromMinutes(outlook.Minutes)),
            RainHeadline.StartsIn => Said(RainNextHourStr.Rain_StartsIn, TimeSpan.FromMinutes(outlook.Minutes)),
            RainHeadline.Continues => Said(RainNextHourStr.Rain_OrLonger, window),
            _ => Said(RainNextHourStr.Rain_DryForSpan, window) with { Least = RainNextHourStr.Rain_Dry.Text(locale), LeastHeld = null },
        };
    }

    /// <summary>The quarters, the one under way first; a dry one is a stub.</summary>
    public static MeterColumns Bars(RainOutlook outlook)
    {
        ArgumentNullException.ThrowIfNull(outlook);
        return new(
            [.. outlook.Steps.Take(RainRules.WindowSteps).Select(s => new MeterColumn(s.Millimetres, Quiet: !RainRules.IsWet(s.Millimetres)))],
            0,
            Math.Max(Top, outlook.Steps.Select(s => s.Millimetres).DefaultIfEmpty(0).Max()));
    }
}
