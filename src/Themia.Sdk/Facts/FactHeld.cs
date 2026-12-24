using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;

namespace Themia.Sdk.Facts;

/// <summary>
/// [S-22443] <see cref="HeldTime"/> for the one-fact card's figures and phrases ([S-21976]): the same sentence said of the present time, length
/// or date, and of the widest.
/// </summary>
public static class FactHeld
{
    /// <summary>The widest length under a day, under two hours (a twilight) and under an hour (a difference).</summary>
    public static TimeSpan Day => HeldTime.LengthUnder(Strings.Current, TimeSpan.FromDays(1));

    public static TimeSpan Hour => HeldTime.LengthUnder(Strings.Current, TimeSpan.FromHours(2));

    public static TimeSpan Minutes => HeldTime.LengthUnder(Strings.Current, TimeSpan.FromHours(1));

    /// <summary>
    /// <paramref name="said"/> with the room of each of <paramref name="widest"/>, which are measured as they begin a line, in capitals: the
    /// present wording is.
    /// </summary>
    public static FactWords Of(FactWords said, params IEnumerable<FactWords> widest)
    {
        ArgumentNullException.ThrowIfNull(said);
        return new FactWords(said.Ways) { AsIs = said.AsIs, Held = [.. widest.Select(w => new FactWords([.. w.Ways.Select(FactCard.Capital)]))] };
    }

    /// <summary>The time as a figure.</summary>
    public static FactFigure Time(TimeOnly at) => FactFigure.Of(at) with { Held = [.. HeldTime.Clocks.Select(t => FactFigure.Of(t))] };

    /// <summary>The widest time a row can have.</summary>
    public static string Time() => HeldTime.Clock(Strings.Current);

    /// <summary>What <paramref name="say"/> says of a time, with the room of the widest one.</summary>
    public static FactWords Time(TimeOnly at, Func<TimeOnly, FactWords> say)
    {
        ArgumentNullException.ThrowIfNull(say);
        return Of(say(at), HeldTime.Clocks.Select(say));
    }

    /// <summary>The length as a figure, as the app writes it.</summary>
    public static FactFigure Length(TimeSpan length) => FactFigure.Of(length) with { Held = [FactFigure.Of(Day)] };

    /// <summary>The shortest there is of a length: "5h".</summary>
    public static FactFigure Short(TimeSpan length) => One(length) with { Held = [One(Day), One(Minutes)] };

    /// <summary>What <paramref name="say"/> says of a length, with the room of <paramref name="widest"/>.</summary>
    public static FactWords Length(TimeSpan length, TimeSpan widest, Func<TimeSpan, FactWords> say)
    {
        ArgumentNullException.ThrowIfNull(say);
        return Of(say(length), say(widest));
    }

    /// <summary>A date in <paramref name="style"/> with the room of the widest weekday and month.</summary>
    public static FactFigure Date(DateOnly date, DateStyle style)
        => FactFigure.Of(LocaleFormat.Date(Strings.Current, date, style)) with { Held = [FactFigure.Of(Date(style))] };

    /// <summary>The widest date a row can have.</summary>
    public static string Date(DateStyle style) => HeldTime.Date(Strings.Current, style);

    private static FactFigure One(TimeSpan length) => FactFigure.Of(ShortSpan.One(Strings.Current, length));
}
