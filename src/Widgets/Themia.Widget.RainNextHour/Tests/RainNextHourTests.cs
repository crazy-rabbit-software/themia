using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.RainNextHour.Tests;

/// <summary>[S-21200]..[S-21203] Rain in the next two hours: its answers, its facts, its bars.</summary>
public sealed class RainNextHourTests
{
    private static readonly WidgetDescriptor Kind = new RainNextHourModule().Descriptor;
    private static readonly DateOnly Wednesday = new(2026, 12, 23);

    private static ForecastDay Day(int ahead, double rain, double chance, int code = 3)
        => new(Wednesday.AddDays(ahead), code, 5, 12, rain) { PrecipitationChance = chance };

    /// <summary>The week of the sample: rain today, dry, then rain on Monday.</summary>
    private static readonly ForecastDay[] Week = [Day(0, 2.6, 75, 61), Day(1, 0.2, 25), Day(2, 0, 5), Day(3, 0, 0), Day(4, 0, 10), Day(5, 5.8, 85, 80), Day(6, 0.1, 20)];

    /// <summary>Two hours from the quarter that began at <paramref name="hour"/>:30 or :00, read ten minutes into it.</summary>
    private static RainSky Sky(double[] amounts, IReadOnlyList<ForecastDay>? days = null, Locale locale = Locale.En, int hour = 10, int minute = 30, double chance = 75)
    {
        var start = new DateTimeOffset(2026, 12, 23, hour, minute, 0, TimeSpan.Zero);
        RainStep[] steps = [.. amounts.Select((mm, i) => new RainStep(start.AddMinutes(15 * (i + 1)), mm))];
        RainChance[] chances = [new(new DateTimeOffset(2026, 12, 23, hour, 0, 0, TimeSpan.Zero), chance)];
        return new RainSky(RainRules.Outlook(new RainNowcast(steps, chances), start.AddMinutes(10)), days ?? Week, Wednesday, TimeZoneInfo.Utc, locale);
    }

    private static readonly double[] Coming = [0, 0, 0.2, 0.5, 0.6, 0.6, 0.5, 0.2, 0, 0];
    private static readonly double[] Ending = [0, 0, 0.2, 0.5, 0.6, 0.6, 0.5, 0];
    private static readonly double[] Now = [0.7, 0.7, 0.6, 0.4, 0, 0, 0, 0];
    private static readonly double[] None = new double[8];
    private static readonly double[] On = [.. Enumerable.Repeat(0.7, 8)];

    private static AnswerSheet Sheet(RainSky sky) => RainSay.Sheet(sky, null);

    private static IEnumerable<string> Words(IEnumerable<AnswerText>? texts) => (texts ?? []).Select(t => t.Words);

    [Fact]
    public void S21200_it_has_one_look_a_title_bar_and_no_metric_s_choices()
    {
        var config = new RainNextHourConfig();
        Assert.IsNotAssignableFrom<IStyled>(config);
        Assert.IsNotAssignableFrom<IMetricStyle>(config);
        Assert.IsNotAssignableFrom<IChartLooks>(config);
        config.Head.Title = "Out";
        Assert.Equal("Out", ((RainNextHourConfig)config.Clone()).Head.Title);
        Assert.Equal((300, 160), (Kind.Sizing(config).Natural.Width, Kind.Sizing(config).Natural.Height));
        Assert.Empty(Kind.Sizing(config).Problems());
        Assert.Equal("When rain starts or stops, in 15-minute steps", Kind.Describe(Locale.En));
    }

    [Theory]
    [InlineData("graphBehind")]
    [InlineData("graphBelow")]
    [InlineData("row")]
    [InlineData("thinRow")]
    [InlineData("tile")]
    public void S21200_a_saved_style_of_the_old_card_opens_as_the_one_look_its_place_kept(string style)
    {
        var json = $$"""{ "style": "{{style}}", "trend": "Arrow", "chart": "area", "span": 120, "latitude": 47.4, "longitude": 8.5, "locationName": "Zurich" }""";
        var config = JsonSerializer.Deserialize(json, RainNextHourJsonContext.Default.RainNextHourConfig)!;
        Assert.Equal((47.4, 8.5, "Zurich"), (config.Latitude!.Value, config.Longitude!.Value, config.LocationName));
        Assert.Empty(config.Repair());
        var again = JsonNode.Parse(JsonSerializer.Serialize(config, RainNextHourJsonContext.Default.RainNextHourConfig))!.AsObject();
        Assert.All(new[] { "style", "trend", "chart", "span" }, name => Assert.False(again.ContainsKey(name), name));
    }

    [Fact]
    public void S21201_rain_on_its_way()
    {
        var sheet = Sheet(Sky(Coming));
        Assert.Equal(["Rain in 15m"], Words(sheet.Answer));
        Assert.Equal(["Light, 11 AM to 12:30 PM", "Light, until 12:30 PM", "Until 12:30 PM"], Words(sheet.Line).Select(w => w));
        Assert.Equal(("15", "15m", "Rain", "15m"), (sheet.Dot[0].Words, sheet.Tag[0].Words, sheet.PairName[0].Words, sheet.PairValue[0].Words));
        Assert.Equal(("2.6 mm", "75% chance"), (sheet.Figure!.Words, sheet.FigureLine!.Words));
        Assert.Equal("Light, 2.6 mm until 12:30 PM", sheet.RowLine![0].Words);
        Assert.Equal(["Rain in", "15m", "Until 12:30 PM", "Light"], sheet.Tile.Select(l => l.Wordings[0].Words));
    }

    [Fact]
    public void S21201_raining_now_says_when_it_is_dry_and_whether_it_comes_back()
    {
        var sheet = Sheet(Sky(Now));
        Assert.Equal(["Rain stops in 45m", "Dry in 45m"], Words(sheet.Answer));
        Assert.Equal("Moderate, until 11:30 AM", sheet.Line[0].Words);
        Assert.Equal(["Dry in", "45m", "Moderate now"], sheet.Tile.Select(l => l.Wordings[0].Words));

        var again = Sheet(Sky([0.7, 0, 0, 0, 0.3, 0.3, 0, 0]));
        Assert.Equal(["Rain again at 11:30 AM"], Words(again.Line));
        var after = RainSay.Facts(Sky([0.7, 0, 0, 0, 0.3, 0.3, 0, 0]), 1)[0];
        Assert.Equal("Rain again at 11:30 AM", after[0].Values[0].Text);

        // Its row says it: the line over the rows says when this rain ends.
        Assert.Equal(["Rain again at 11:30 AM"], Words(again.LineOver!([])));
        Assert.DoesNotContain("Rain again at 11:30 AM", Words(again.LineOver(after)));
    }

    [Fact]
    public void S21201_rain_with_no_end_in_the_window_promises_none()
    {
        var sheet = Sheet(Sky(On));
        Assert.Equal([$"Rain for {Formatting.Duration(Locale.En, TimeSpan.FromHours(2))}"], Words(sheet.Answer));
        Assert.Equal("Moderate, no end in sight yet", sheet.Line[0].Words);

        // The quarter after the window is dry: the rain ends with the window.
        Assert.Equal("Moderate, until 12:30 PM", Sheet(Sky([.. On, 0])).Line[0].Words);
        Assert.Contains("After that", RainSay.Facts(Sky([.. On, 0]), 1)[0].Select(f => f.Name));
        Assert.Equal(["After that", "After"], RainSay.Facts(Sky([.. On, 0]), 1)[0].Single(f => f.Name == "After that").Names);
        Assert.Equal("Moderate, no end in sight yet", Sheet(Sky([.. On, 0.3])).Line[0].Words);

        // Rain on its way that reaches the window's end names no time either.
        Assert.DoesNotContain(Words(Sheet(Sky([0, 0, 0.2, 0.5, 0.6, 0.6, 0.5, 0.2])).Line), w => w.Contains("PM", StringComparison.Ordinal));
        Assert.DoesNotContain("After that", RainSay.Facts(Sky(On), 1)[0].Select(f => f.Name));
    }

    [Fact]
    public void S21201_dry_says_when_it_rains_next()
    {
        ForecastDay[] dryToday = [Day(0, 0, 10), .. Week[1..]];
        var sheet = Sheet(Sky(None, dryToday));
        Assert.Equal([$"Dry for {Formatting.Duration(Locale.En, TimeSpan.FromHours(2))}"], Words(sheet.Answer));
        Assert.Equal(["Next rain Monday, 5.8 mm", "Next rain Monday"], Words(sheet.Line));
        Assert.Equal(["No rain before Monday", "No rain before Mon"], Words(sheet.BarLine));
        Assert.Null(sheet.Figure);
        Assert.Equal(RainSay.DryGraph, sheet.GraphLeast);

        Assert.Equal(["No rain in sight"], Words(Sheet(Sky(None, [Day(0, 0, 0), Day(1, 0, 0)])).Line));
        Assert.Equal("Next rain tomorrow, 3.0 mm", Sheet(Sky(None, [Day(0, 0, 0), Day(1, 3, 80)])).Line[0].Words);

        // Rain that today still holds is named, never denied; without days only the window speaks.
        Assert.Equal("Today 2.6 mm, 75% chance", Sheet(Sky(None)).Line[0].Words);
        Assert.Equal(["0 mm"], Words(Sheet(Sky(None, [])).Line));
    }

    [Fact]
    public void S21201_a_window_too_short_to_speak_says_so()
    {
        var sheet = Sheet(Sky([0.3, 0.3]));
        Assert.Equal("Rain", sheet.Answer[0].Words);
        Assert.Equal("No forecast for the next hour", sheet.Line[0].Words);
        Assert.False(sheet.Graph);
    }

    [Fact]
    public void S21201_midnight_and_the_24_hour_clock()
    {
        var late = new double[] { 0, 0, 0.3, 0.3, 0, 0, 0, 0 };
        Assert.Equal("Light, 11:45 PM to 12:15 AM", Sheet(Sky(late, hour: 23, minute: 15)).Line[0].Words);
        var german = Words(Sheet(Sky(late, locale: Locale.De, hour: 23, minute: 15)).Line).First();
        Assert.Contains(LocaleFormat.Time(Locale.De, new TimeOnly(0, 15)), german, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21201_lengths_and_times_read_as_the_app_writes_them(Locale locale)
    {
        var sheet = Sheet(Sky(Coming, locale: locale, minute: 15));
        Assert.Contains(Formatting.Duration(locale, TimeSpan.FromMinutes(15)), sheet.Answer[0].Words, StringComparison.Ordinal);
        Assert.Contains(LocaleFormat.Time(locale, new TimeOnly(12, 15)), sheet.Line[0].Words, StringComparison.Ordinal);
        Assert.Contains(Formatting.Duration(locale, TimeSpan.FromHours(2)), Sheet(Sky(None, locale: locale)).Answer[0].Words, StringComparison.Ordinal);
    }

    [Fact]
    public void S21202_the_facts_in_order_and_none_without_days()
    {
        var facts = RainSay.Facts(Sky(Ending), 1)[0];
        Assert.Equal(["After that", "Heaviest", "Monday"], facts.Select(f => f.Name));
        Assert.Equal(["Dry until Monday", "11:30 AM to 12 PM, still light", "Light showers, 5.8 mm, 85%"], facts.Select(f => f.Values[0].Text));
        Assert.Equal([["After that", "Heaviest"], ["Monday"]], RainSay.Facts(Sky(Ending), 2).Select(c => c.Select(f => f.Name).ToArray()));
        Assert.Equal(["Heaviest"], RainSay.Facts(Sky(Ending, []), 1)[0].Select(f => f.Name));
        Assert.Empty(RainSay.Facts(Sky(None, []), 1));

        // More of today's rain than the window holds may still come: no dry days are promised.
        Assert.DoesNotContain("After that", RainSay.Facts(Sky(Ending, [Day(0, 9, 90), .. Week[1..]]), 1)[0].Select(f => f.Name));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(300)]
    [InlineData(800)]
    public void S21203_eight_bars_on_a_fixed_scale_each_over_its_own_time(double width)
    {
        var plot = RainBars.Of(Sky(Coming), width, 74, 53, 48, 12);
        Assert.Equal(8, plot.Bars.Count);
        var slot = width / 8;
        Assert.All(plot.Bars.Select((b, i) => (b, i)), p =>
        {
            Assert.Equal((p.i + 0.5) * slot, p.b.Left + (p.b.Width / 2), 6);
            Assert.True(p.b.Width <= RainBars.Widest && slot - p.b.Width >= RainBars.Gap && p.b.Height <= 53);
        });
        Assert.Equal([true, true, false, false, false, false, false, false], plot.Bars.Select(b => b.Dry));
        Assert.Equal(width < 260 ? ["Now", "11:30 AM"] : ["Now", "11 AM", "11:30 AM", "12 PM"], plot.Labels.Select(l => l.Text));
        Assert.All(plot.Labels, l => Assert.Contains(plot.Bars, b => Math.Abs(b.Left + (b.Width / 2) - l.At) < 0.001));

        // Moderate rain's line stands over light bars, with its word's whole line under the graph's top.
        Assert.NotNull(plot.Moderate);
        Assert.True(plot.Moderate >= AnswerType.Caption.LineHeight && plot.Bars.Max(b => b.Height) < 53 - plot.Moderate);
    }

    [Fact]
    public void S21203_the_word_of_moderate_rain_never_stands_on_a_bar()
    {
        double[] heavy = [0, 0, 0.8, 2.4, 3.1, 1.9, 0.4, 0];
        foreach (var amounts in new[] { Coming, Now, On, heavy, [2, 2, 0, 0, 0, 0, 0, 2.5], [0.7, 0, 0, 0, 0, 0, 0, 0] })
        {
            foreach (var (width, height) in from w in new[] { 100, 110, 160, 200, 300, 800 } from h in new[] { 74, 100, 200, 400 } select (w, h))
            {
                var (foot, at) = (height - 21.0, $"{string.Join(' ', amounts)} {width}x{height}");
                var plot = RainBars.Of(Sky(amounts), width, height, foot, 52, 12);
                var (left, top) = plot.Word;
                if (plot.Moderate is not { } line)
                {
                    Assert.True(amounts.Max() >= 2, at);
                    continue;
                }

                // It names its line, never a height far over it.
                Assert.True(line - (top + AnswerType.Caption.LineHeight) <= foot / 4, at);
                Assert.True(left >= 0 && left + 52 <= width && top >= 0, at);
                Assert.All(plot.Bars.Where(b => b.Left < left + 52 && b.Left + b.Width > left), b => Assert.True(foot - b.Height >= top + AnswerType.Caption.LineHeight - 1, $"{at}: {b}"));
            }
        }
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21201_every_strip_names_what_its_minutes_are_of_and_gives_them_their_unit(Locale locale)
    {
        foreach (var (amounts, minutes) in new[] { (Coming, 15), (Now, 45) })
        {
            var sheet = Sheet(Sky(amounts, locale: locale));
            var whole = Formatting.Duration(locale, TimeSpan.FromMinutes(minutes));
            for (var width = 60; width <= 800; width += 10)
            {
                foreach (var height in new[] { 20, 30 })
                {
                    var said = AnswerPlan.Lay(sheet, new AnswerBox(width, height), AnswerWalk.Measure).Pieces.Where(p => p.Text is not null).Select(p => p.Text!.Words).ToList();
                    Assert.True(said.Any(w => w.Contains(whole, StringComparison.Ordinal)), $"{width}x{height}: {string.Join(" / ", said)}");
                    Assert.True(width < 160 || said[0] != whole, $"{width}x{height}: {string.Join(" / ", said)}");
                }
            }
        }
    }

    [Fact]
    public void S21203_a_dry_window_s_dashes_stay_with_the_words()
    {
        var sheet = Sheet(Sky(None));
        foreach (var (width, height) in new[] { (110, 300), (200, 400), (300, 200), (400, 700), (800, 600) })
        {
            var pieces = AnswerPlan.Lay(sheet, new AnswerBox(width, height, width >= 160 ? 30 : 0), AnswerWalk.Measure).Pieces;
            var graph = pieces.Single(p => p.Part == AnswerPart.Graph);
            Assert.True(graph.Height == RainSay.DryGraph && graph.Y - pieces.Where(p => p != graph).Max(p => p.Bottom) <= FamilySpace.S2, $"{width}x{height}: {graph}");
        }
    }

    [Fact]
    public void S21203_a_drizzle_stays_low_a_downpour_raises_the_scale_and_a_dry_window_has_no_line()
    {
        double Most(params double[] amounts) => RainBars.Of(Sky(amounts), 300, 120, 99, 48, 12).Bars.Max(b => b.Height);
        Assert.True(Most(0.1, 0.1, 0, 0, 0, 0, 0, 0) < Most(0.6, 0.6, 0, 0, 0, 0, 0, 0));
        Assert.InRange(Most(8, 2, 0, 0, 0, 0, 0, 0), 60, 99);
        Assert.Null(RainBars.Of(Sky(None), 300, 120, 99, 48, 12).Moderate);
        Assert.Null(RainBars.Of(Sky(Coming), 300, 60, 39, 48, 12).Moderate);
        Assert.All(RainBars.Small(Sky(Coming).Outlook, 88, 32), b => Assert.True(b.Height <= 32 && b.Left >= 0 && b.Left + b.Width <= 88));
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21200_a_larger_box_says_what_the_smaller_one_said(Locale locale)
    {
        var end = LocaleFormat.Time(locale, new TimeOnly(12, 30));
        var stops = LocaleFormat.Time(locale, new TimeOnly(11, 30));
        var amount = WeatherWords.Millimetres(locale, 2.6);
        string[] lost =
        [
            .. AnswerWalk.Losses(Sheet(Sky(Coming, locale: locale)), "15", amount, end),
            .. AnswerWalk.Losses(Sheet(Sky(Coming[..8], locale: locale)), "15", amount),
            .. AnswerWalk.Losses(Sheet(Sky(Coming)), "ight"),
            .. AnswerWalk.Losses(Sheet(Sky(Now, locale: locale)), "45", WeatherWords.Millimetres(locale, 2.4), stops),
            .. AnswerWalk.Losses(RainSay.Sheet(Sky(Coming, locale: locale), "From 8:12"), "15"),
        ];
        Assert.True(lost.Length == 0, $"{lost.Length}: " + string.Join("\n", lost.Take(40)));
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21201_the_two_sides_of_a_line_are_one_size(Locale locale)
    {
        foreach (var amounts in new[] { Coming, Now, On, None })
        {
            CardWalk.Level(Sheet(Sky(amounts, locale: locale)));
        }
    }

    [Fact]
    public void S21201_the_form_is_the_same_for_a_drizzle_and_a_downpour_in_the_morning_and_at_night()
    {
        var drizzle = Sheet(Sky([0, 0.1, 0.1, 0, 0, 0, 0, 0], hour: 8, minute: 0, chance: 5));
        var downpour = Sheet(Sky([0, 5.5, 5.5, 0, 0, 0, 0, 0], hour: 20, minute: 0, chance: 100));
        var differ = AnswerWalk.Differences(drizzle, downpour, s => [.. s.Answer, .. s.AnswerElse, .. s.Line, .. s.NarrowLine ?? []]);
        Assert.True(differ.Count == 0, $"{differ.Count}: " + string.Join("\n", differ.Take(20)));
    }

    [Fact]
    public void S21200_every_box_keeps_its_parts_inside()
    {
        static double Measure(AnswerText text, TypeStep step) => text.Runs.Sum(r => r.Text.Length * r.On(step).FontSize * 0.55);
        foreach (var amounts in new[] { Coming, Now, On, None })
        {
            var sheet = Sheet(Sky(amounts));
            for (var width = 20; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    var bar = AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? 30 : 0;
                    var plan = AnswerPlan.Lay(sheet, new AnswerBox(width, height, bar), Measure);
                    Assert.NotEmpty(plan.Pieces);
                    Assert.All(plan.Pieces, p => Assert.True(p.X >= 0 && p.Right <= width && p.Bottom <= height - bar, $"{width}x{height} {p.Part} {p.Text}"));
                }
            }
        }
    }

    [Fact]
    public void S16201_the_sentence_and_the_total_fold_into_the_graph_they_touch_over_their_boxes()
    {
        // The Rain group as the split placed it: the sentence over the graph over the total; a total elsewhere alone.
        var document = JsonNode.Parse("""
            { "views": [ { "name": "Home", "widgets": [
                { "id": "o", "config": { "kind": "rainOutlook", "latitude": 47.4, "longitude": 8.5 } },
                { "id": "g", "config": { "kind": "rainNextHour", "latitude": 47.4, "longitude": 8.5 } },
                { "id": "t", "config": { "kind": "rainTotal", "latitude": 47.4, "longitude": 8.5, "trend": "None" } },
                { "id": "lone", "config": { "kind": "rainTotal" } }
            ], "arrangement": { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "o", "column": 100, "row": 100, "columns": 200, "rows": 50 }, { "id": "g", "column": 100, "row": 150, "columns": 200, "rows": 80 }, { "id": "t", "column": 100, "row": 230, "columns": 200, "rows": 30 }, { "id": "lone", "column": 600, "row": 600, "columns": 200, "rows": 30 } ] } } ] }
            """)!;

        var notes = KindMerges.Replace(document);

        var widgets = document["views"]![0]!["widgets"]!.AsArray();
        var boxes = document["views"]![0]!["arrangement"]!["boxes"]!.AsArray();
        (string, string, double, double, double, double) Row(JsonNode? w)
        {
            var b = boxes.Single(b => (string)b!["id"]! == (string)w!["id"]!)!;
            return ((string)w!["id"]!, (string)w["config"]!["kind"]!, (int)b["column"]! / 1000.0, (int)b["row"]! / 1000.0, (int)b["columns"]! / 1000.0, (int)b["rows"]! / 1000.0);
        }

        Assert.Equal([("g", "rainNextHour", 0.1, 0.1, 0.2, 0.16), ("lone", "rainNextHour", 0.6, 0.6, 0.2, 0.03)], widgets.Select(Row));
        Assert.Equal(2, notes.Count);
    }
}
