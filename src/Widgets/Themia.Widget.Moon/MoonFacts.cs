using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Moon;

/// <summary>
/// [S-21261] [S-21262] The moon as the meters' facts: how much is lit and when it is full or new next in the title bar, the moons from tonight to
/// then under it. A full or new moon is said by its day, never by a clock time: the model behind it is good to a day ([S-04]). Pure.
/// </summary>
public static class MoonFacts
{
    public static IReadOnlyList<string> Titles(Locale locale) => [MoonStr.WidgetsC_Moon_Label.Text(locale)];

    public static MeterFacts Of(Locale locale, DateTimeOffset now, TimeZoneInfo zone, bool southern)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var moon = MoonPhase.At(now);
        var next = MoonPhase.NextMajor(now);

        // On the day of a full or new moon it is that one until midnight, whichever hour it falls in.
        var last = MoonPhase.NextMajor(now.AddDays(-1.5));
        var turn = Days(last) == 0 ? last : next;
        var days = Days(turn);
        var full = turn.Name == MoonPhaseName.FullMoon;
        var share = Formatting.Percent(locale, days == 0 ? Math.Round(moon.Illumination) : moon.Illumination);
        var name = (full ? MoonStr.Moon_Word_Full : MoonStr.Moon_Word_New).Text(locale);
        string Said(int count) => count == 0
            ? MoonStr.Moon_TurnToday.Format(locale, ("moon", name))
            : MoonStr.Moon_Turn.Format(locale, ("moon", name), ("when", LocaleFormat.Relative(locale, RelativeUnit.Day, count)));
        var lit = MoonStr.Moon_ShareLit.Format(locale, ("share", share));
        var title = Titles(locale)[0];
        return new MeterFacts(title, new MeterWord(Said(days), Least: share, Held: HeldTime.Widest([Said(days), Said(14)])) { LeastHeld = "100%" })
        {
            Detail = new MeterWord(lit, Held: MoonStr.Moon_ShareLit.Format(locale, ("share", Formatting.Percent(locale, 1)))),
            Picture = new MeterMoons(moon.Phase, days == 0 ? moon.Phase : full ? 0.5 : 1, southern),
            Tooltip = $"{title}: {lit}\n{Said(days)}",
        };

        int Days(MoonEvent at) => Day(at.At).DayNumber - Day(now).DayNumber;
        DateOnly Day(DateTimeOffset at) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);
    }
}
