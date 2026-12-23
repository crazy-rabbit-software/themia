using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-20775] How the sun's day stands in its card.</summary>
public enum SunForm
{
    /// <summary>The path across the sky, the card its plot.</summary>
    Arc,

    /// <summary>A strip: the daylight as a flat bar with the sun on it, sunrise before it and sunset after it.</summary>
    Strip,

    /// <summary>The day as a bar from the card's left edge to its right.</summary>
    Bar,

    /// <summary>The day as a bar from the card's top to its foot, midnight at either end.</summary>
    Column,

    /// <summary>The next event and its time, as the item base draws it: a card too small for a drawing.</summary>
    Next,
}

/// <summary>[S-20775] The least card a drawing of the sun reads in, and how much taller than wide it stands at least (0: any shape).</summary>
public readonly record struct SunNeed(SunForm Form, double Width, double Height, double Tall = 0)
{
    public bool Holds(double width, double height) => width >= Width && height >= Height && height >= width * Tall;
}

/// <summary>
/// [S-20775] The sun's forms (WR-156, WR-157), the first its card holds. A plot is drawn to its card's edges and stretches with
/// them, so its need is the least card its marker and its curve are told apart in, not a size to scale from. Pure.
/// </summary>
public static class SunForms
{
    /// <summary>The least side of a sky with a path in it.</summary>
    public const double ArcLeast = 48;

    /// <summary>The least length of a day's bar, and its least breadth: the sun's dot with room round it.</summary>
    public const double BarLeast = 64, BarBreadth = 16;

    /// <summary>From this many times as tall as wide the day's bar runs down the card.</summary>
    public const double Upended = 1.5;

    /// <summary>The least of the bar between a strip's two times, at their own size.</summary>
    public const double StripBar = 64;

    /// <summary>The strip's times, their gap to the bar.</summary>
    public static TypeStep StripStep => FamilyType.Body;

    public const double StripGap = FamilySpace.S2;

    /// <summary>A strip at its times' own size, <paramref name="time"/> the widest one: the times and the least bar between them.</summary>
    public static FormNeed StripNeed(double time) => new(1, (2 * (time + StripGap)) + StripBar, StripStep.FontSize, StripStep.FontSize) { Centred = true };

    /// <summary>
    /// The form of <paramref name="style"/> in a card <paramref name="width"/> by <paramref name="height"/>; <paramref name="time"/>:
    /// the width of its widest time of day at <see cref="StripStep"/>, 0 where nothing rises or sets (the strip has nothing to say).
    /// </summary>
    public static SunForm Fit(SunStyle style, double width, double height, double time)
    {
        SunNeed[] forms = style == SunStyle.DayBar
            ? [new(SunForm.Column, BarBreadth, BarLeast, Upended), new(SunForm.Bar, BarLeast, BarBreadth)]
            : [new(SunForm.Arc, ArcLeast, ArcLeast), new(SunForm.Column, BarBreadth, BarLeast, Upended)];
        foreach (var form in forms)
        {
            if (form.Holds(width, height))
            {
                return form.Form;
            }
        }

        return time > 0 && style != SunStyle.DayBar && FormFit.Legible(StripNeed(time), StripScale(time, width, height)) ? SunForm.Strip : SunForm.Next;
    }

    /// <summary>The scale a strip is drawn at: its times fill the card's height until the bar between them is at its least.</summary>
    public static double StripScale(double time, double width, double height) => FormFit.ScaleOf(StripNeed(time), width, height);

    /// <summary>[S-20778] The least plot that says its times: an arc's sky, a bar's length and breadth, a column's.</summary>
    public const double TimesArc = 200, TimesLength = 200, TimesBreadth = 96, TimesColumn = 160;

    /// <summary>
    /// [S-20778] The scale a plot's two times are drawn at (<paramref name="time"/> the widest at <see cref="StripStep"/>), 0 where it has
    /// no room for them: with the plot's marks, in an arc in the free corners over its path, along a bar at the daylight's ends, beside a column's
    /// track. A plot as large as a new card has none: its shape says it all.
    /// </summary>
    public static double TimesScale(SunForm form, double width, double height, double time)
    {
        var sky = SunLayout.Natural(SunStyle.Arc);
        var bar = SunLayout.Natural(SunStyle.DayBar);
        var scale = form switch
        {
            SunForm.Arc when Math.Min(width, height) >= TimesArc => Marks(width, height, sky.Width, sky.Height),
            SunForm.Bar when width >= TimesLength && height >= TimesBreadth => Marks(width, height, bar.Width, bar.Height),
            SunForm.Column when height >= TimesColumn => Math.Min(
                Marks(height, width, bar.Width, bar.Height),
                time > 0 ? ((width / 2) - FamilySpace.Inset - FamilySpace.S3) / time : 0),
            _ => 0,
        };
        return time > 0 && scale * StripStep.FontSize >= ScaleFloor.Text ? scale : 0;
    }

    /// <summary>
    /// [S-20778] Where the two times start along a bar <paramref name="length"/> long whose daylight is <paramref name="day"/> of it, <paramref name="rise"/> and
    /// <paramref name="set"/> wide: outside the daylight at its ends, inside them where the night is too short, null where neither holds them.
    /// </summary>
    public static (double Rise, double Set)? TimesAt((double From, double To) day, double length, double rise, double set, double gap)
    {
        var (from, to) = (day.From * length, day.To * length);
        if (from >= rise + (2 * gap) && length - to >= set + (2 * gap))
        {
            return (from - gap - rise, to + gap);
        }

        return to - from >= rise + set + (3 * gap) ? (from + gap, to - gap - set) : null;
    }

    /// <summary>
    /// How much larger or smaller than at the natural card (<paramref name="naturalWidth"/> by <paramref name="naturalHeight"/>) the plot's marks are drawn: with the
    /// card, by the axis that grew the least, so a large sky has a large sun; never under the marker's legible size.
    /// </summary>
    public static double Marks(double width, double height, double naturalWidth, double naturalHeight)
        => Math.Max(MarksLeast, Math.Min(width / naturalWidth, height / naturalHeight));

    /// <summary>The marks' least: a dot of 8 on a stroke of a hairline and a half.</summary>
    public const double MarksLeast = 2.0 / 3;
}
