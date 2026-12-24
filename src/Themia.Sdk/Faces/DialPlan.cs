using Themia.Sdk.Kit;

namespace Themia.Sdk.Faces;

/// <summary>[S-21478] A mark of a dial: a line from the rim inwards, in the dial's own box.</summary>
public readonly record struct DialMark(double X1, double Y1, double X2, double Y2, double Stroke, ColourRole Role);

/// <summary>[S-21478] An hour's numeral: the middle of its text in the dial's own box.</summary>
public readonly record struct DialNumeral(int Hour, double X, double Y);

/// <summary>[S-21478] A hand: how far it reaches out from the dial's middle, how far behind it, and how thick it is.</summary>
public readonly record struct DialHand(double Reach, double Tail, double Width)
{
    /// <summary>The radius of its ends.</summary>
    public double Round => Width / 2;
}

/// <summary>
/// [S-21478] A dial of a side, as data: more marks as it grows (the quarters from 28, the hours from 60, the minutes from 120, the numerals from
/// 170), its strokes in steps, never scaled. Pure: the view draws it and turns the hands.
/// </summary>
public sealed record DialPlan(double Side, double Rim, ColourRole RimRole, IReadOnlyList<DialMark> Marks, IReadOnlyList<DialNumeral> Numerals, DialHand Hour, DialHand Minute, DialHand Second, double Hub)
{
    /// <summary>From these sides a dial has its quarters, its hours, its minutes and its numerals.</summary>
    public const double Quarters = 28, Hours = 60, Minutes = 120, Numbered = 170;

    /// <summary>The marks' distance from the rim, and the numerals' middle from it.</summary>
    private const double MarkInset = 4, NumeralInset = 25;

    /// <summary>The minute hand ends this far from the rim at the least where there are numerals, so it covers none.</summary>
    private const double HandInset = NumeralInset + 9;

    /// <summary>The dial of <paramref name="side"/>.</summary>
    public static DialPlan Of(double side)
    {
        var radius = side / 2;
        (double X, double Y) At(double minute, double reach)
        {
            var angle = minute * Math.PI / 30;
            return (radius + (reach * Math.Sin(angle)), radius - (reach * Math.Cos(angle)));
        }

        List<DialMark> marks = [];
        for (var minute = 0; side >= Quarters && minute < 60; minute++)
        {
            var hour = minute % 5 == 0;
            if (hour ? side < Hours && minute % 15 != 0 : side < Minutes)
            {
                continue;
            }

            var outer = radius - MarkInset;
            var (from, to) = (At(minute, outer - (hour && side >= Minutes ? 2 * MarkInset : MarkInset)), At(minute, outer));
            marks.Add(new(from.X, from.Y, to.X, to.Y, hour ? FamilyShape.Stroke : FamilyShape.Hairline, hour ? ColourRole.TextSecondary : ColourRole.TextTertiary));
        }

        List<DialNumeral> numerals = [];
        for (var hour = 1; side >= Numbered && hour <= 12; hour++)
        {
            var (x, y) = At(hour * 5, radius - NumeralInset);
            numerals.Add(new(hour, x, y));
        }

        var (hourHand, minuteHand, hub) = side switch
        {
            < 40 => (1.8, 1.3, 1.4),
            < 120 => (3.0, 2.0, 3.0),
            < 240 => (5.0, 3.0, 5.0),
            _ => (6.0, 4.0, 5.0),
        };
        return new(
            side,
            side < Quarters ? FamilyShape.Hairline : FamilyShape.Stroke,
            side < Quarters ? ColourRole.TextTertiary : ColourRole.Track,
            marks,
            numerals,
            new(radius * 0.46, 0, hourHand),
            new(Math.Min(radius * 0.7, Math.Max((Numbered / 2) - HandInset, radius - HandInset)), 0, minuteHand),
            new(radius * 0.78, radius * 0.12, 1.5),
            hub * 2);
    }
}
