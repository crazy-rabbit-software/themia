using Themia.Core.Localization;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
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
    /// [S-19846] The sentence's short form, for a narrow card: "Rain in 15 min", "Stops in 30 min", "Rain for 2 hours", "Dry for 2 hours"; none
    /// for an outdated window (the kind's name stands there, the sentence as why).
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
    /// [S-19851] The figure: the rain the window holds in all, with its unit ("2.6 mm"; a dry window "0 mm"); null for a window too short
    /// to speak for the hour.
    /// </summary>
    public static string? Amount(RainOutlook outlook)
    {
        ArgumentNullException.ThrowIfNull(outlook);
        return outlook.Headline == RainHeadline.Outdated ? null : outlook.Total > 0 ? WeatherReport.Precipitation(outlook.Total) : $"{LocaleFormat.Integer(0)} mm";
    }

    /// <summary>
    /// [S-19851] The window's quarters as the graph's bars: each its share of heavy rain (<see cref="RainRules.BarShare"/>), always
    /// <see cref="RainRules.WindowSteps"/> of them (a short window's missing ones dry), "Now" under the first and every half hour named.
    /// </summary>
    public static FactCourse Quarters(RainOutlook outlook)
    {
        ArgumentNullException.ThrowIfNull(outlook);
        double At(int i) => i < outlook.Steps.Count ? RainRules.BarShare(outlook.Steps[i].Millimetres) : 0;
        return new FactCourse([At(0), .. Enumerable.Range(0, RainRules.WindowSteps).Select(At), 0], 0, 1)
        {
            Now = AnswerSay.Now(Strings.Current),
            Likely = double.Epsilon,
            Hours =
            [
                .. Enumerable.Range(1, RainRules.WindowSteps - 1).Select(i => (At: i + 1, Span: i * RainRules.Step))
                    .Where(q => q.Span.Minutes % 30 == 0).Select(q => new FactHour(q.At, Formatting.Duration(q.Span), 0)),
            ],
        };
    }
}
