using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-20775] How the sun's day stands in its card.</summary>
public enum SunForm
{
    /// <summary>The sun's glyph: the least card.</summary>
    Glyph,

    /// <summary>The glyph and the next event's time after it.</summary>
    NextBeside,

    /// <summary>The glyph over the next event's time.</summary>
    NextUnder,

    /// <summary>A strip: the daylight as a flat bar with the sun on it, sunrise before it and sunset after it.</summary>
    Strip,

    /// <summary>The same down a column: sunrise, the daylight, sunset.</summary>
    Upright,

    /// <summary>The path across the sky, the card its plot, the times in its free top corners.</summary>
    Arc,

    /// <summary>The path over a row of the two times, under its feet.</summary>
    ArcOver,

    /// <summary>The day as a bar from the card's left edge to its right, the times under its ends.</summary>
    Bar,

    /// <summary>The day as a bar from the card's top to its foot, midnight at either end, the times beside it.</summary>
    Column,
}

/// <summary>
/// [S-20775] The form a card holds: how large its times are drawn (0: none are) and whether they carry their AM or PM.
/// </summary>
public readonly record struct SunFit(SunForm Form, double Time, bool Meridiem)
{
    /// <summary>Whether it says both of the day's times; else the next one, if any.</summary>
    public bool Both => Form >= SunForm.Strip && Time > 0;

    public bool Next => Form is SunForm.NextBeside or SunForm.NextUnder;
}

/// <summary>
/// [S-20775] The sun's forms (WR-156, WR-157). The next event's time is the one thing; the other time, the day drawn and the AM or PM join
/// it and stay. A plot is drawn to its card's edges and stretches with them; its times have one size, a rule of the card alone
/// (<see cref="Time"/>), so none of them gets smaller as the card grows whichever form it takes. Pure.
/// </summary>
public static class SunForms
{
    /// <summary>The times' step, scaled to the size a form draws them at.</summary>
    public static TypeStep TimeStep => FamilyType.Body;

    /// <summary>The times in a card up to a new one: from the least size legible, the figures alone up to <see cref="Middle"/>, whole from there on.</summary>
    public const double Least = ScaleFloor.Text, Middle = 11, Whole = 14;

    /// <summary>A strip or a column shorter than a plot; the least plot over its times; the least day bar over its own.</summary>
    public const double ArcLeast = 48, BarLeast = 36, UprightLeast = 72;

    /// <summary>From this many times as tall as wide the day's bar runs down the card, and from this width beside its times.</summary>
    public const double Upended = 1.5, ColumnLeast = 152;

    /// <summary>The least bar between a strip's times, the gap at its ends, the gap between two times in a row.</summary>
    public const double StripBar = 40, StripGap = FamilySpace.S2, TimesGap = 4;

    /// <summary>The least glyph, its gap to the time beside it, and the least margin that pair keeps.</summary>
    public const double GlyphLeast = ScaleFloor.Glyph, GlyphGap = 2, PairInset = 1.5;

    /// <summary>
    /// The form of <paramref name="style"/> in a card <paramref name="width"/> by <paramref name="height"/>. <paramref name="time"/> and
    /// <paramref name="figures"/>: the width of the language's widest time of day, whole and without its AM or PM, for each DIP of its size;
    /// <paramref name="both"/>: the sun rises and sets today.
    /// </summary>
    public static SunFit Fit(SunStyle style, double width, double height, double time, double figures, bool both)
    {
        var bar = style == SunStyle.DayBar;
        var plot = Math.Ceiling((2 * figures * Least) + (2 * PlotInset(0)) + TimesGap);
        var whole = WholeFrom(time);
        if (!both)
        {
            // A day without a sunrise or a sunset: its drawing without times.
            return bar && height >= BarLeast && width >= plot ? new SunFit(height >= width * Upended ? SunForm.Column : SunForm.Bar, 0, false)
                : !bar && height >= ArcLeast && width >= plot ? new SunFit(SunForm.Arc, 0, false)
                : Next(width, height, figures);
        }

        if (width >= plot && height >= (bar ? BarLeast : ArcLeast))
        {
            var meridiem = width >= whole;
            var size = Time(style, width, height, time, figures);
            if (!bar)
            {
                return new SunFit(meridiem && CornersHold(width, height, size * time, size) ? SunForm.Arc : SunForm.ArcOver, size, meridiem);
            }

            var form = height < width * Upended ? SunForm.Bar : width >= ColumnLeast ? SunForm.Column : SunForm.Upright;
            return new SunFit(form, size, meridiem);
        }

        if (width >= StripFrom(figures))
        {
            var room = width - (2 * FamilySpace.Inset) - (2 * StripGap) - StripBar;
            var size = Math.Min(bar ? Middle : Whole, room / (2 * time));
            return size >= Middle - 0.001 ? new SunFit(SunForm.Strip, size, true) : new SunFit(SunForm.Strip, Middle, false);
        }

        return width >= (figures * Least) + (2 * GlyphGap) && height >= UprightLeast ? new SunFit(SunForm.Upright, Least, false)
            : height >= UprightLeast ? new SunFit(SunForm.Column, 0, false)
            : Next(width, height, figures);
    }

    /// <summary>
    /// The size a plot's times are drawn at: the figures alone as the width holds the two in a row, whole from where that is
    /// no smaller, then with the plot's marks over a new card's.
    /// </summary>
    public static double Time(SunStyle style, double width, double height, double time, double figures)
    {
        if (width < WholeFrom(time))
        {
            return Small(width, figures);
        }

        var row = (width - (2 * FamilySpace.Inset) - FamilySpace.S2) / (2 * time);
        if (style != SunStyle.DayBar)
        {
            var sky = SunLayout.Natural(SunStyle.Arc);
            return Math.Min(row, Whole * Math.Max(1, Math.Min(width / sky.Width, height / sky.Height)));
        }

        // Under the bar's dot, in what the card's height leaves there.
        var line = SunLayout.Natural(SunStyle.DayBar);
        var under = Math.Max(Middle, ((height / 2) - FamilySpace.S2 - 2) / LineInk.FaceCap);
        return Math.Min(row, Math.Min(under, Whole * Math.Max(1, Math.Min(width / line.Width, height / (2 * ArcLeast)))));
    }

    /// <summary>The width two whole times stand in a row from at the size the figures alone have by then.</summary>
    private static double WholeFrom(double time) => (2 * time * Middle) + (2 * FamilySpace.Inset) + FamilySpace.S2;

    private static double Small(double width, double figures) => Math.Clamp((width - (2 * PlotInset(width)) - TimesGap) / (2 * figures), Least, Middle);

    /// <summary>A strip says both times from the width their figures hold at their middle size.</summary>
    private static double StripFrom(double figures) => (2 * figures * Middle) + (2 * FamilySpace.Inset) + (2 * StripGap) + 24;

    /// <summary>The next event's time and the glyph: beside it, or over it in a card taller for it.</summary>
    private static SunFit Next(double width, double height, double figures)
    {
        var size = Small(width, figures);
        var over = GlyphLeast + GlyphGap + (size * LineInk.FaceCap) + (2 * FamilySpace.CentredInsetAt(height));
        if (height >= over && height > width / 2 && width >= (figures * size) + (2 * PairInset))
        {
            return new SunFit(SunForm.NextUnder, size, false);
        }

        return width >= GlyphLeast + GlyphGap + (figures * size) + (2 * PairInset) ? new SunFit(SunForm.NextBeside, size, false) : new SunFit(SunForm.Glyph, 0, false);
    }

    /// <summary>The inset the times keep under a plot at its sides: a small card's fifteenth, the family's in a large one.</summary>
    public static double PlotInset(double width) => Math.Clamp(width / 15, 4, FamilySpace.Inset);

    /// <summary>
    /// [S-20778] Whether a sky's top corners hold a time <paramref name="wide"/> wide at <paramref name="size"/> clear of the path in every season: the
    /// path is never higher over the horizon than the parabola through its feet and noon.
    /// </summary>
    public static bool CornersHold(double width, double height, double wide, double size)
    {
        var share = (FamilySpace.Inset + wide) / width;
        var free = share < 0.5 ? (1 - (2 * share)) * (1 - (2 * share)) * Horizon * height : 0;
        return free >= FamilySpace.Inset + (size * LineInk.FaceCap) + FamilySpace.S1;
    }

    /// <summary>The horizon's place down the plot.</summary>
    private const double Horizon = 0.84;

    /// <summary>
    /// [S-20778] Where the two times start along a bar <paramref name="length"/> long whose daylight is <paramref name="day"/> of it, <paramref name="rise"/> and
    /// <paramref name="set"/> wide: outside the daylight at its ends, never past <paramref name="inset"/> of the card's.
    /// </summary>
    public static (double Rise, double Set) TimesAt((double From, double To) day, double length, double rise, double set, double gap, double inset)
        => (Math.Max(inset, Math.Min((day.From * length) - gap - rise, length - inset - set - gap - rise)),
            Math.Min(length - inset - set, Math.Max((day.To * length) + gap, inset + rise + gap)));

    /// <summary>
    /// How much larger or smaller than at the natural card (<paramref name="naturalWidth"/> by <paramref name="naturalHeight"/>) the plot's marks are drawn: with the
    /// card, by the axis that grew the least, so a large sky has a large sun; never under the marker's legible size.
    /// </summary>
    public static double Marks(double width, double height, double naturalWidth, double naturalHeight)
        => Math.Max(MarksLeast, Math.Min(width / naturalWidth, height / naturalHeight));

    /// <summary>The marks' least: a dot of 8 on a stroke of a hairline and a half.</summary>
    public const double MarksLeast = 2.0 / 3;
}
