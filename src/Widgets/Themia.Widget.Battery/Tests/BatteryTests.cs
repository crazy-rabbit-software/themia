using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Battery.Tests;

/// <summary>[S-21446] [S-21447] This PC's battery on the meters' card: its facts, its rows, and its card at every size.</summary>
public sealed class BatteryTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static readonly BatteryPack Pack = new(false, 70_000, 66_500, 51_900, -14_100, 11_900, 212, 31, "Li-ion", "Sample", 1);

    private static MeterFacts Facts(BatteryPower? power, BatteryPack? pack = null, bool read = true, double from = 0.91)
    {
        var track = new MeterSpanTrack(3600, 1);
        if (power?.Percent is { } percent)
        {
            track.Take([.. Enumerable.Range(0, 3600).Select(i => Math.Round(from + (((percent / 100.0) - from) * i / 3599), 2))], 3600);
        }

        var answer = BatteryAnswer.Of(read, power, pack);
        return BatteryFacts.Of(Locale.En, answer, new BatteryWords(Locale.En, answer, At, TimeZoneInfo.Utc, HourCycle.H24), pack, track.Read());
    }

    private static string Said(IEnumerable<MeterWord>? words) => string.Concat((words ?? []).Select(w => w.Value + w.Unit));

    private static MeterFacts Draining => Facts(new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221)), Pack);

    private static MeterFacts Charging => Facts(new BatteryPower(true, 64, true, true, null), new BatteryPack(false, 57_000, 52_000, 33_280, 18_000, 12_400, 210, 31, "Li-ion", "Sample", 1), from: 0.29);

    [Fact]
    public void S21446_the_time_leads_the_charge_stands_beside_it_and_the_hour_behind_says_what_was_used()
    {
        var facts = Draining;
        Assert.Equal(("3h 41m left", "3h 41m", "78%"), (Said(facts.Lead), Said(facts.ShortLead), Said([facts.Figure])));
        Assert.Equal(["3", "41"], facts.Lead!.Select(w => w.Value));
        Assert.True(facts.FigureAtEnd);
        Assert.Equal(("Lasts until 14:23", "13% used in the last hour"), (facts.Contexts[0].Text, facts.Asides[0].Text));
        Assert.Equal(("Last hour", "Empty"), (facts.LegendStart, facts.LegendEnds[0].Text));

        Assert.Equal(("1h 2m to full", "35% gained in the last hour", "Full"), (Said(Charging.Lead), Charging.Asides[0].Text, Charging.LegendEnds[0].Text));
    }

    [Fact]
    public void S21446_without_an_estimate_the_charge_leads_alone_and_without_a_battery_only_why()
    {
        var facts = Facts(new BatteryPower(true, 78, false, false, null));
        Assert.Null(facts.Lead);
        Assert.False(facts.FigureAtEnd);
        Assert.Null(facts.Plot!.Ahead);
        Assert.Empty(facts.LegendEnds);

        var none = Facts(new BatteryPower(false, null, true, false, null));
        Assert.True(none.Bare);
        Assert.Equal(("--", "No battery"), (none.Figure.Value, none.Contexts[0].Text));
        Assert.Null(none.Share);
        Assert.Null(none.Plot);
    }

    [Fact]
    public void S21447_each_row_stands_only_where_the_pack_says_it()
    {
        static string[] Rows(MeterFacts facts) => [.. facts.Rows.Select(r => $"{r.Fact.Name}: {r.Fact.Values[0].Text}")];
        Assert.Equal(["Power drawn now: 14 W", "Energy left: 52 of 67 Wh", "Health: 95% of new", "Charge cycles: 212"], Rows(Draining));
        Assert.Equal("Power taken now: 18 W", Rows(Charging)[0]);

        var power = new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221));
        Assert.Empty(Rows(Facts(power)));
        Assert.Equal(["Charge cycles: 212"], Rows(Facts(power, new BatteryPack(true, null, null, null, null, null, 212, null, null, null, 1))));
        Assert.Equal("Power drawn now: 5.2 W", Rows(Facts(power, Pack with { Rate = -5_200 }))[0]);
    }

    [Fact]
    public void S21446_its_card_holds_together_at_every_size()
    {
        MeterFacts[] states = [Draining, Charging, Facts(new BatteryPower(true, 12, false, false, null)), Facts(null, read: false)];
        foreach (var facts in states)
        {
            // The title bar stands from 100 x 90 on; hidden, or in a smaller box, there is none.
            foreach (var bar in new[] { 0.0, 32 })
            {
                for (var width = bar > 0 ? 100 : 20; width <= 800; width += 6)
                {
                    var rows = 0;
                    for (var height = bar > 0 ? 90 : 20; height <= 800; height += 6)
                    {
                        var face = MeterLayout.Fit(facts, new MeterRoom(width, height, bar), Wide);
                        MeterWalk.Holds(face, width, height - bar);
                        var now = face.Parts.OfType<MeterLines>().Sum(l => l.Rows.Count);
                        Assert.True(now >= rows, $"{width} x {height}: {now} rows after {rows}");
                        rows = now;
                    }
                }
            }
        }
    }

    [Fact]
    public void S21446_a_larger_card_never_says_less()
    {
        MeterWalk.NeverSaysLess(Draining, Wide, ("name", ["Battery"]), ("charge", ["78"]), ("time", ["3h 41m"]), ("end", ["14:23"]), ("used", ["13%"]), ("power", ["Power"]), ("cycles", ["ycles"]), ("picture", ["(picture)"]));
        MeterWalk.NeverSaysLess(Charging, Wide, ("name", ["Battery"]), ("charge", ["64"]), ("time", ["1h 2m"]), ("end", ["11:44"]), ("gained", ["35%"]), ("power", ["Power"]), ("picture", ["(picture)"]));
        // [S-20967] Without a reading the reason stands in the figure's place.
        MeterWalk.NeverSaysLess(Facts(null, read: false), Wide, ("name", ["Battery"]), ("nothing", ["--", "Loading"]), ("why", ["Loading"]));
    }

    /// <summary>The time is what the card is about: the word "charge" goes first, then the name. In one line it has room beside the share from 100 wide.</summary>
    [Fact]
    public void S21446_the_small_forms_say_the_charge_and_how_long()
    {
        foreach (var (facts, share, time) in new[] { (Draining, "78", "3h 41m"), (Charging, "64", "1h 2m") })
        {
            for (var width = 60; width <= 800; width += 10)
            {
                for (var height = width < 100 ? 40 : 20; height <= 800; height += 10)
                {
                    foreach (var bar in width >= 100 && height >= 90 ? new[] { 0.0, 32 } : [0.0])
                    {
                        string[] said = [.. MeterLayout.Fit(facts, new MeterRoom(width, height, bar), Wide).Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text)))];
                        Assert.True(said.Any(t => t.Contains(share, StringComparison.Ordinal)) && said.Any(t => t.Contains(time, StringComparison.Ordinal)), $"{width}x{height}: {string.Join(" | ", said)}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21446_its_form_never_follows_the_time_left()
    {
        static MeterFacts At(int percent, int minutes, uint left) => Facts(new BatteryPower(true, percent, false, false, TimeSpan.FromMinutes(minutes)), Pack with { RemainingCapacity = left }, from: 1);
        MeterWalk.KeepsItsForm(Wide, At(78, 221, 51_900), At(99, 1130, 66_000), At(50, 180, 33_000), At(6, 25, 4_000));
    }

    [Fact]
    public void S21446_from_a_day_on_no_clock_is_said_and_every_other_part_keeps_its_place()
    {
        static MeterFacts At(TimeSpan left) => Facts(new BatteryPower(true, 90, false, false, left), Pack, from: 1);
        var (under, over) = (At(new TimeSpan(23, 59, 0)), At(TimeSpan.FromDays(1)));
        for (var width = 100; width <= 800; width += 10)
        {
            for (var height = 90; height <= 400; height += 10)
            {
                MeterFace Face(MeterFacts facts) => MeterLayout.Fit(facts, new MeterRoom(width, height, 32), Wide);
                static string Text(MeterPart part) => part is MeterText text ? string.Concat(text.Runs.Select(r => r.Text)) : string.Empty;
                var (day, less) = (Face(over).Parts, Face(under).Parts);
                Assert.DoesNotContain(day, p => Text(p).Contains(':', StringComparison.Ordinal));
                static bool Clock(MeterPart part) => Text(part).StartsWith("Lasts until", StringComparison.Ordinal) || Text(part).StartsWith("Until", StringComparison.Ordinal);
                Assert.Equal(less.Where(p => !Clock(p)).Select(p => (p.GetType(), p.Box.X, p.Box.Y, p.Box.Height)), day.Select(p => (p.GetType(), p.Box.X, p.Box.Y, p.Box.Height)));
            }
        }
    }

    [Fact]
    public void S21442_an_amount_never_stands_without_its_span()
    {
        foreach (var facts in new[] { Draining, Charging })
        {
            for (var width = 100; width <= 800; width += 10)
            {
                for (var height = 90; height <= 400; height += 10)
                {
                    string[] said = [.. MeterLayout.Fit(facts, new MeterRoom(width, height, 32), Wide).Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text)))];
                    Assert.True(said.Contains("Last hour") || !said.Any(t => t.EndsWith("used", StringComparison.Ordinal) || t.EndsWith("gained", StringComparison.Ordinal)), $"{width}x{height}: {string.Join(" | ", said)}");
                }
            }
        }
    }

    [Fact]
    public void S21443_the_way_ahead_goes_to_empty_or_to_full_at_the_estimate_and_there_is_none_without_one()
    {
        Assert.Equal((0.78, 0.0), (Draining.Plot!.Ahead!.Now, Draining.Plot.Ahead.End));
        Assert.Equal(3600 / (3600 + (221 * 60.0)), Draining.Plot.Ahead.At, 6);
        Assert.Equal((0.64, 1.0), (Charging.Plot!.Ahead!.Now, Charging.Plot.Ahead.End));
        Assert.Null(Facts(new BatteryPower(true, 78, false, false, null)).Plot!.Ahead);
    }

    /// <summary>A text's width near to Segoe UI Variable's: narrow letters and blanks 0.32 em, digits 0.54, the rest 0.6 (<see cref="HeroFit"/> reckons every letter wide).</summary>
    private static double Wide(string text, MeterStep step)
        => text.Sum(c => char.IsDigit(c) ? 0.54 : "fijlrt ,.:".Contains(c, StringComparison.Ordinal) ? 0.32 : 0.6) * MeterSteps.Of(step).FontSize;

    [Fact]
    public void S21446_its_page_has_no_style_and_a_new_card_is_the_meters()
    {
        var kind = ModuleCatalog.Of(new WidgetId("battery"));
        Assert.Empty(kind.Sizing(new BatteryConfig()).Problems());
        Assert.Equal(new SizeDip(300, 130), kind.Sizing(new BatteryConfig()).Natural);
        Assert.False(WidgetStyles.Offers(new WidgetId("battery")));

        var config = new BatteryConfig { SpanSeconds = 900 };
        Assert.Equal(900, ((BatteryConfig)config.Clone()).SpanSeconds);
    }
}

/// <summary>What must hold of every card the meters' layout lays.</summary>
file static class MeterWalk
{
    public static void Holds(MeterFace face, double width, double height)
    {
        Assert.NotEmpty(face.Parts);
        for (var i = 0; i < face.Parts.Count; i++)
        {
            var (part, box) = (face.Parts[i], face.Parts[i].Box);
            var where = $"{part.GetType().Name} {box} in {width} x {height}";
            Assert.True(box is { X: >= 0, Y: >= 0 } && box.X + box.Width <= width + 0.5 && box.Y + box.Height <= height + 0.5, $"past the card: {where}");
            Assert.True(new[] { box.X, box.Y, box.Width, box.Height }.All(v => v == Math.Floor(v)), $"no whole DIPs: {where}");
            foreach (var other in face.Parts.Skip(i + 1).Select(p => p.Box))
            {
                Assert.False(
                    box.X < other.X + other.Width && other.X < box.X + box.Width && box.Y < other.Y + other.Height && other.Y < box.Y + box.Height,
                    $"on another part {other}: {where}");
            }
        }
    }

    /// <summary>[S-20956] The same parts on the same steps at the same heights, whatever the live values are.</summary>
    public static void KeepsItsForm(MeterRuler ruler, params MeterFacts[] states)
    {
        static string Form(MeterFace face) => string.Join(" | ", face.Parts.Select(p => $"{p.GetType().Name} {p.Box.Y} {p.Box.Height} {(p is MeterText t ? $"{t.Runs[0].Step} {t.AtEnd}" : p is MeterLines l ? string.Join(", ", l.Rows.Select(r => r.Fact.Name)) : string.Empty)}"));
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += height < 160 ? 10 : 40)
            {
                double bar = width >= 100 && height >= 90 ? 32 : 0;
                string[] forms = [.. states.Select(s => Form(MeterLayout.Fit(s, new MeterRoom(width, height, bar), ruler)))];
                Assert.All(forms, f => Assert.True(f == forms[0], $"{width}x{height}: {forms[0]} became {f}"));
            }
        }
    }

    /// <summary>What each said thing is known by, over every box from 20 to 800, the title bar standing from 100 x 90: a box that contains another never says less.</summary>
    public static void NeverSaysLess(MeterFacts facts, MeterRuler ruler, params (string Thing, string[] Any)[] things)
    {
        const int Step = 10;
        var said = new Dictionary<(int, int), bool[]>();
        var lost = new List<string>();
        for (var width = 20; width <= 800; width += Step)
        {
            for (var height = 20; height <= 800; height += Step)
            {
                double bar = width >= 100 && height >= 90 ? 32 : 0;
                var face = MeterLayout.Fit(facts, new MeterRoom(width, height, bar), ruler);
                string[] texts =
                [
                    bar > 0 ? facts.Title : string.Empty,
                    .. face.Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text))),
                    .. face.Parts.OfType<MeterLines>().SelectMany(l => l.Rows).Select(r => r.Fact.Name),
                    face.Parts.Any(p => p is MeterTrack or MeterGraph) ? "(picture)" : string.Empty,
                ];
                bool[] now = [.. things.Select(t => t.Any.Any(a => texts.Any(x => x.Contains(a, StringComparison.Ordinal))))];
                said[(width, height)] = now;
                foreach (var smaller in new[] { (width - Step, height), (width, height - Step) })
                {
                    if (said.TryGetValue(smaller, out var before))
                    {
                        lost.AddRange(things.Where((_, i) => before[i] && !now[i]).Select(t => $"{t.Thing}: {smaller.Item1}x{smaller.Item2} says it, {width}x{height} does not"));
                    }
                }
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count} lost: {string.Join("; ", lost.Take(12))}");
    }
}
