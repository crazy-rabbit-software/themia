using Themia.Core.Localization;
using Themia.Widget.RainNextHour;

namespace Themia.Core.Widgets;

/// <summary>[S-5124] [S-19851] The words the rain widget prints: its sentence, its detail and its amount.</summary>
public static class RainText
{
    /// <summary>[S-5124] The rain headline in words: the item's title ("Rain in 15 min", "No rain in the next 2 hours").</summary>
    public static string Headline(RainOutlook outlook)
    {
        ArgumentNullException.ThrowIfNull(outlook);
        var minutes = ("minutes", LocaleFormat.Integer(outlook.Minutes));
        return outlook.Headline switch
        {
            RainHeadline.StartsIn => RainNextHourStr.Online_Rain_StartsIn.Format(minutes),
            RainHeadline.StopsIn => RainNextHourStr.Online_Rain_StopsIn.Format(minutes),
            RainHeadline.Continues => RainNextHourStr.Online_Rain_Continues.Text(),
            RainHeadline.Dry => RainNextHourStr.Online_Rain_Dry.Text(),
            _ => RainNextHourStr.Online_Rain_Outdated.Text(),
        };
    }

    /// <summary>
    /// [S-19846] The sentence's short form, the tile's title (its 110 holds it on two lines): "Rain in 15 min", "Stops in 30 min",
    /// "Rain for 2 hours", "Dry for 2 hours"; none for an outdated window (the kind's name stands there, the sentence as why).
    /// </summary>
    public static string? TileHeadline(RainOutlook outlook)
    {
        ArgumentNullException.ThrowIfNull(outlook);
        return TileHeadline(Strings.Current, outlook.Headline, outlook.Minutes);
    }

    private static string? TileHeadline(Locale locale, RainHeadline headline, int minutes)
    {
        var count = ("minutes", LocaleFormat.Integer(locale, minutes));
        return headline switch
        {
            RainHeadline.StartsIn => RainNextHourStr.Online_Rain_StartsIn.Format(locale, count),
            RainHeadline.StopsIn => RainNextHourStr.Online_Rain_Tile_StopsIn.Format(locale, count),
            RainHeadline.Continues => RainNextHourStr.Online_Rain_Tile_Continues.Text(locale),
            RainHeadline.Dry => RainNextHourStr.Online_Rain_Tile_Dry.Text(locale),
            _ => null,
        };
    }

    /// <summary>[S-19846] Every short form the tile may draw in <paramref name="locale"/>, at its widest minutes.</summary>
    public static IEnumerable<string> TileSentences(Locale locale)
    {
        var minutes = (RainRules.WindowSteps - 1) * (int)RainRules.Step.TotalMinutes;
        return new[] { RainHeadline.StartsIn, RainHeadline.StopsIn, RainHeadline.Continues, RainHeadline.Dry }
            .Select(h => TileHeadline(locale, h, minutes)!);
    }

    public static string Intensity(RainIntensity intensity) => (intensity switch
    {
        RainIntensity.Heavy => RainNextHourStr.Online_Rain_Intensity_Heavy,
        RainIntensity.Moderate => RainNextHourStr.Online_Rain_Intensity_Moderate,
        _ => RainNextHourStr.Online_Rain_Intensity_Light,
    }).Text();

    /// <summary>
    /// [S-19851] The item's detail line under the sentence: the heaviest rain in the window, and the hour's chance where the reply
    /// has one (a dry hour's only when above nothing); parts the window has nothing for are left out. The total is the value's.
    /// </summary>
    public static string Detail(RainOutlook outlook)
    {
        ArgumentNullException.ThrowIfNull(outlook);

        var parts = new List<string>(2);
        var heaviest = outlook.Steps.Count == 0 ? RainIntensity.None : outlook.Steps.Max(s => RainRules.Intensity(s.Millimetres));

        if (outlook.Headline != RainHeadline.Outdated && heaviest > RainIntensity.None)
        {
            parts.Add(Intensity(heaviest));
        }

        if (outlook.Chance is { } chance && (heaviest > RainIntensity.None || chance > 0))
        {
            parts.Add(RainNextHourStr.Online_Rain_Chance.Format(("percent", LocaleFormat.Percent(Strings.Current, chance))));
        }

        return string.Join(" · ", parts);
    }

    /// <summary>
    /// [S-19845] Every sentence the title may carry in <paramref name="locale"/>, at its widest minutes (the window's last
    /// quarter), so the least width holds each whole (WR-10). The outdated one stands as why, under the kind's name.
    /// </summary>
    public static IEnumerable<string> Sentences(Locale locale)
    {
        var minutes = ("minutes", LocaleFormat.Integer(locale, (RainRules.WindowSteps - 1) * (long)RainRules.Step.TotalMinutes));
        return
        [
            RainNextHourStr.Online_Rain_StartsIn.Format(locale, minutes),
            RainNextHourStr.Online_Rain_StopsIn.Format(locale, minutes),
            RainNextHourStr.Online_Rain_Continues.Text(locale),
            RainNextHourStr.Online_Rain_Dry.Text(locale),
        ];
    }

    /// <summary>[S-19845] Every detail the subtitle may carry in <paramref name="locale"/>: each intensity with the widest chance.</summary>
    public static IEnumerable<string> Details(Locale locale)
    {
        var chance = RainNextHourStr.Online_Rain_Chance.Format(locale, ("percent", LocaleFormat.Percent(locale, 100)));
        return new[] { RainNextHourStr.Online_Rain_Intensity_Heavy, RainNextHourStr.Online_Rain_Intensity_Moderate, RainNextHourStr.Online_Rain_Intensity_Light }
            .Select(i => $"{i.Text(locale)} · {chance}").Append(RainNextHourStr.Online_Rain_Outdated.Text(locale));
    }

    /// <summary>
    /// [S-19851] The value: the rain the window holds in all, with its unit ("2.6 mm"; a dry window "0 mm"), the number the arrow
    /// compares; a window too short to speak for the hour has none ("--", unavailable).
    /// </summary>
    public static MetricValue Amount(RainOutlook outlook)
    {
        ArgumentNullException.ThrowIfNull(outlook);
        if (outlook.Headline == RainHeadline.Outdated)
        {
            return MetricValue.Unread;
        }

        var text = outlook.Total > 0 ? WeatherReport.Precipitation(outlook.Total) : $"{LocaleFormat.Integer(0)} mm";
        return new MetricValue(text, outlook.Total);
    }

    /// <summary>
    /// [S-19851] The window's quarters as the graph's series: each its share of the fixed scale (<see cref="RainRules.BarShare"/>; a dry
    /// one nothing, drawn as its rest), always <see cref="RainRules.WindowSteps"/> of them (a short window's missing ones dry).
    /// </summary>
    public static IReadOnlyList<double?> Quarters(RainOutlook? outlook)
        => [.. Enumerable.Range(0, RainRules.WindowSteps).Select(i => (double?)(outlook is not null && i < outlook.Steps.Count ? RainRules.BarShare(outlook.Steps[i].Millimetres) : 0))];
}
