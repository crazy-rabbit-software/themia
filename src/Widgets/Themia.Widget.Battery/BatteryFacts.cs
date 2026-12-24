using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Battery;

/// <summary>[S-21446] The battery's answer as the facts the meters' card lays (<see cref="MeterFacts"/>). Pure.</summary>
public static class BatteryFacts
{
    /// <summary>Its name; it has no shorter one: where it does not fit, the figure stands alone.</summary>
    public static IReadOnlyList<string> Titles(Locale locale) => [BatteryStr.Widget_Battery_Label.Text(locale)];

    /// <param name="span">What the charge did over the config's span.</param>
    /// <param name="pack">What the pack says of itself; null: nothing.</param>
    public static MeterFacts Of(Locale locale, BatteryAnswer answer, BatteryWords words, BatteryPack? pack, MeterSpan span)
    {
        ArgumentNullException.ThrowIfNull(answer);
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(span);
        var titles = Titles(locale);
        if (answer.Percent is not { } percent)
        {
            return new MeterFacts(titles[0], new MeterWord("--"))
            {
                Role = ColourRole.TextSecondary,
                Contexts = Worded(words.Context, words.Context),
                Bare = true,
                Tooltip = ReadingTexts.Values([titles[0], words.Context[0]]),
            };
        }

        var widest = words.Widest;
        var change = BatteryCourse.Change(span, answer.Standing == BatteryStanding.Charging);
        var asides = change is { } moved
            ? During(locale, span, moved)
            : [];
        return new MeterFacts(titles[0], MeterWords.ShareFigure(locale, percent / 100.0))
        {
            Role = answer.Warning ?? ColourRole.TextPrimary,
            Lead = answer.Ahead is null ? null : Said(locale, words.Lead, widest.Lead),
            ShortLead = words.Short is { } brief && widest.Short is { } most ? Said(locale, brief, most) : null,
            ShortLeadContexts = Worded(words.Under, widest.Under),
            FigureAtEnd = answer.Ahead is not null,
            ShareName = BatteryStr.Battery_Share.Text(locale),
            Share = percent / 100.0,
            SmallContexts = Worded(words.Small, widest.Small),
            SmallKeeps = answer.Ahead is not null,
            NameGives = answer.Ahead is not null,
            Contexts = Worded(words.Context, widest.Context),
            BesideContexts = Worded(words.Beside, widest.Beside),
            Asides = asides,
            AsideStays = true,
            Plot = ChargeCourse.Plot(percent / 100.0, answer.Ahead, answer.Standing == BatteryStanding.Charging, span),
            LegendStart = MeterWords.Legend(locale, span),
            LegendEnds = words.End.Length > 0 ? [words.End] : [],
            TrackInRow = true,
            Rows = Rows(locale, answer, pack),
            TwoRowsEarly = true,
            Tooltip = ReadingTexts.Values([titles[0], words.Lead.Text, words.Share, words.Context[0], .. asides.Take(1).Select(a => a.Text)]),
        };
    }

    /// <summary>
    /// [S-21447] The pack's facts, the most telling first, each only where the pack says it: the power it gives (or takes), the energy in it, its
    /// health, its charge cycles.
    /// </summary>
    private static IReadOnlyList<MeterRow> Rows(Locale locale, BatteryAnswer answer, BatteryPack? pack)
    {
        if (pack is not { } said)
        {
            return [];
        }

        var rows = new List<MeterRow>(4);
        if (said is { Relative: false, Rate: { } rate } && (answer.Standing == BatteryStanding.Charging ? rate > 0 : rate < 0))
        {
            var (name, brief) = rate > 0 ? (BatteryStr.Battery_Row_Taken, BatteryStr.Battery_Row_TakenShort) : (BatteryStr.Battery_Row_Drawn, BatteryStr.Battery_Row_DrawnShort);
            var watts = Math.Abs((long)rate) / 1000.0;
            string Watts(double value, int decimals) => Strings.Format(locale, Str.Details_Units_Watts, ("value", LocaleFormat.Number(locale, value, decimals)));
            rows.Add(MeterRow.Of(name.Text(locale), Watts(watts, watts < 9.95 ? 1 : 0), brief.Text(locale)) with { Held = Watts(888, 0) });
        }

        if (said is { Relative: false, RemainingCapacity: { } left, FullCapacity: { } full })
        {
            string Number(double milliwattHours) => LocaleFormat.Number(locale, milliwattHours / 1000, 0);
            string Of(double part) => BatteryStr.Battery_Row_EnergyOf.Format(locale, ("left", Number(part)), ("full", Strings.Format(locale, Str.Details_Units_WattHours, ("value", Number(full)))));
            var name = answer.Standing == BatteryStanding.Charging ? BatteryStr.Battery_Row_EnergyShort : BatteryStr.Battery_Row_Energy;
            rows.Add(MeterRow.Of(name.Text(locale), Of(left), BatteryStr.Battery_Row_EnergyShort.Text(locale)) with { Held = FigureTemplate.Of(Of(full)) });
        }

        if (BatteryDetailRules.Health(said) is { } health)
        {
            rows.Add(MeterRow.Of(Strings.Get(locale, Str.Details_Battery_Health), BatteryStr.Battery_Row_HealthOf.Format(locale, ("percent", LocaleFormat.Percent(locale, Math.Round(Math.Min(health, 1.5) * 100))))));
        }

        if (said.Cycles is { } cycles)
        {
            rows.Add(MeterRow.Of(BatteryStr.Battery_Row_Cycles.Text(locale), LocaleFormat.Integer(locale, cycles), BatteryStr.Battery_Row_CyclesShort.Text(locale)));
        }

        return rows;
    }

    /// <summary>"13% used in the last hour", "13% used in 1h"; "13% used" only under a legend that says the span: it is held as wide as the wording with it, so it never stands in for that.</summary>
    private static IReadOnlyList<MeterWording> During(Locale locale, MeterSpan span, BatteryChange change)
    {
        var (moved, time) = (Moved(locale, change), Formatting.Duration(locale, TimeSpan.FromMinutes(MeterWords.Minutes(span))));
        var said = MeterWords.During(locale, span, moved);
        string In(string what) => BatteryStr.Battery_Aside_In.Format(locale, ("what", what), ("time", time));
        return [said[0], new(In(moved.Text), In(moved.Held), Span: true), moved with { Held = In(moved.Held) }];
    }

    /// <summary>"13% used", held at a whole charge.</summary>
    private static MeterWording Moved(Locale locale, BatteryChange change)
    {
        string Say(int percent) => (change.Gained ? BatteryStr.Battery_Aside_Gained : BatteryStr.Battery_Aside_Used).Format(locale, ("percent", LocaleFormat.Percent(locale, percent)));
        return new(Say(change.Percent), FigureTemplate.Of(Say(100)));
    }

    /// <summary>Each wording held at the widest it can become.</summary>
    private static IReadOnlyList<MeterWording> Worded(IReadOnlyList<string> wordings, IReadOnlyList<string> widest)
        => [.. wordings.Zip(widest, static (text, held) => new MeterWording(text, FigureTemplate.Of(held)))];

    /// <summary>
    /// The lead as figures with their words. A time of one part ("25m", "3h") is held as wide as one of two ("3h 41m"), so the lead keeps its
    /// step while the minutes run out.
    /// </summary>
    private static IReadOnlyList<MeterWord> Said(Locale locale, BatteryLead lead, BatteryLead widest)
    {
        var (words, wide) = (Parts(locale, lead), Parts(locale, widest));
        if (words.Count < wide.Count)
        {
            // The part it lacks says nothing and keeps its room.
            var lacks = wide.Count - words.Count;
            words[^1] = words[^1] with { HeldUnit = wide[^1].Unit };
            words.AddRange(wide.Skip(words.Count - 1).Take(lacks).Select(w => new MeterWord(string.Empty, Held: w.Held, HeldUnit: w.Unit)).ToList());
        }

        return words;
    }

    /// <summary>A sentence as figures with the words after each, a time's parts held at two digits; words before the first stand as a unit of none.</summary>
    private static List<MeterWord> Parts(Locale locale, BatteryLead lead)
    {
        var held = LocaleFormat.Integer(locale, 88);
        MeterWord Part(string value, string unit) => new(value, unit, Held: value.Length > 0 ? held : null);
        var words = new List<MeterWord>();
        var at = 0;
        var figure = string.Empty;
        foreach (var next in lead.Figures)
        {
            var found = lead.Text.IndexOf(next, at, StringComparison.Ordinal);
            if (found < 0)
            {
                continue;
            }

            if (figure.Length > 0 || found > at)
            {
                words.Add(Part(figure, lead.Text[at..found]));
            }

            (figure, at) = (next, found + next.Length);
        }

        words.Add(Part(figure, lead.Text[at..]));
        return words;
    }
}
