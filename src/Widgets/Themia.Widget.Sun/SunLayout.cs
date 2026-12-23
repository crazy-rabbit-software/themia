using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-11111] The sun's graphic and its sizes. A picture says what it is, so a card is the graphic, a plot the card's whole
/// box in either style ([S-15812]): the arc 280 × 152 a new one, as flat or tall as the card; the day bar 280 × 36 a new
/// one (its dot in the inset's height). In a card neither reads in, what it draws instead is <see cref="SunForms"/>'s.
/// </summary>
public static class SunLayout
{
    /// <summary>The sun's marker on the arc and on the bar, and the bar's height.</summary>
    public const double Dot = FamilySpace.S3;

    /// <summary>A new card's width.</summary>
    public const double Start = 280;

    /// <summary>[S-11111] The graphic's sizing.</summary>
    public static WidgetSizing Sizing(SunConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (SunFace.BaseOf(config.Style) is { } itemBase)
        {
            // [S-19860] A base style's card is its base's.
            return SunFace.Sizing(itemBase, Themia.Core.Localization.Strings.Current);
        }

        var natural = Natural(config.Style);
        return WidgetSizing.Of(natural.Width, natural.Height);
    }

    /// <summary>[S-11111] A new card of a plot: the day bar one line in the inset ([S-17101]), the arc half as tall as its content is wide.</summary>
    public static SizeDip Natural(SunStyle style)
    {
        const double inset = 2 * FamilySpace.Inset;
        return new SizeDip(Start, inset + (style == SunStyle.DayBar ? Dot : Math.Floor((Start - inset) / 2)));
    }

    /// <summary>
    /// [S-15812] Where the day bar's dot (<paramref name="dot"/> wide) stands along a bar <paramref name="width"/> long at <paramref name="share"/> of
    /// the day: its share of the width, its centre kept a half dot inside either side so the dot is never cut.
    /// </summary>
    public static double DotAt(double share, double width, double dot = Dot)
    {
        var half = dot / 2;
        var at = Math.Clamp(double.IsFinite(share) ? share : 0, 0, 1) * width;
        return width <= dot ? width / 2 : Math.Clamp(at, half, width - half);
    }
}
