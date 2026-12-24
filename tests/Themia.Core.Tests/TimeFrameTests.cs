using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21510]..[S-21516] The frame the alarm and the timers share: the form of a box, the figure's runs and steps, the strip, the rows.</summary>
public sealed class TimeFrameTests
{
    private static readonly Action Nothing = () => { };

    /// <summary>Segoe UI's rough advance, so a width grows with the text and the size as the real one does.</summary>
    private static TimeMeasures Measures(bool barred = false, bool bare = false, double scale = 1)
        => new((text, size, strong) => text.Length * size * scale * (strong ? 0.56 : 0.5), scale, bare, barred, barred ? 30 : 0);

    private static TimeShown Alarm() => new()
    {
        Name = "Work",
        Figure = "6:45 AM",
        Tiny = new("\uEA8F", Glyph: true),
        Short = new("6:45"),
        Line = new(new("Thu"), new("6:45")),
        Mini = new(new("Thu"), new("6:45")),
        Context = ["Tomorrow, in 20 h 3 min", "in 20 h 3 min", "in 20 h"],
        Facts = [new("Rings", "Tomorrow"), new("In", "20 h 3 min")],
        Actions = [new TimeAction("\uEA8F", "On", Nothing) { On = true }],
        Strip = _ => new TimeStrip(Week, [new(TimeLabelsAt.Middle, [.. "Su Mo Tu We Th Fr Sa".Split(' ').Select(d => new TimeLabel(d))])]),
        Foot = Week,
        Rows = _ => new TimeRows([.. Enumerable.Range(25, 7).Select(d => new FactRow($"Fri, Dec {d}", FactValue.Plain("in 2 days")))]) { Heading = "Then" },
    };

    private static readonly TimeSegment[] Week = [new(1), new(1, TimeTone.Past), new(1, TimeTone.Past), new(1), new(1, TimeTone.Now), new(1, TimeTone.Past), new(1)];

    private static TimeShown Ringing() => Alarm() with
    {
        Actions = [],
        Context = ["Ringing now", "Ringing"],
        Facts = [new("Now", "Ringing"), new("Stops", "6:50 AM")],
        Answers = [new TimeAction("\uE823", "Snooze", Nothing) { Word = "Snooze", LongWord = "Snooze 10 min", Main = true }, new TimeAction("\uE711", "Dismiss", Nothing) { Word = "Dismiss" }],
    };

    private static TimeShown Countdown() => new()
    {
        Name = "Trip to Porto",
        ShortName = "Trip",
        Figure = "3 d 5 h",
        Widest = "88 d 88 h",
        LongFigure = "3 d 5 h 18 min",
        Tiny = new("3d"),
        Short = new("3d 5h"),
        Line = new(new("Trip to Porto"), new("3d")),
        Mini = new(new("Trip to Porto"), new("3d 5h")),
        Context = ["Sat, Dec 26, 4:00 PM", "Sat, Dec 26", "Dec 26"],
        Facts = [new("On", "Sat, Dec 26"), new("At", "4:00 PM")],
        Strip = room => new TimeStrip(
            [new(.4, TimeTone.Past), new(1, TimeTone.Past), new(1, TimeTone.Now, .5), new(1), new(1), new(.6)],
            [new(TimeLabelsAt.Span, [.. Enumerable.Range(21, 6).Select(d => new TimeLabel($"Mon {d}"))]), new(TimeLabelsAt.Span, [.. "Mo Tu We Th Fr Sa".Split(' ').Select(d => new TimeLabel(d))])]),
        Foot = [new(1, TimeTone.Now, .38)],
        Tail = room => ("Set Mon, Dec 21", "38 % of the wait is over"),
    };

    private static TimeShown Stopwatch() => new()
    {
        Name = "Stopwatch",
        Figure = "12:34.5",
        Tiny = new("12"),
        Short = new("12:34"),
        Line = new(new("Lap 6"), new("12:34")),
        Mini = new(new("Lap 6"), new("12:34")),
        LineName = "Lap 6",
        Context = ["Lap 6, 1:02.3", "Lap 6"],
        Facts = [new("Lap 6", "1:02.3"), new("Best", "0:58.1", "\uE7BA")],
        Actions = [new TimeAction("\uE769", "Pause", Nothing) { Main = true }, new TimeAction("\uE7C1", "Lap", Nothing), new TimeAction("\uE777", "Reset", Nothing) { Enabled = false }],
        Strip = _ => TimeStrip.Line("No laps yet"),
        Rows = _ => TimeRows.Own(6),
    };

    private static TimeShown Unset() => new()
    {
        Name = string.Empty,
        Says = "Choose a date to count to",
        Tiny = new("\uE787", Glyph: true),
        Short = new("\uE787", Glyph: true),
        Line = new(new("Set up"), new(string.Empty)),
        Mini = new(new("Countdown"), new("No date")),
        Actions = [new TimeAction("\uE787", "Set up", Nothing) { Word = "Set up" }],
    };

    public static TheoryData<string> Kinds => ["alarm", "ringing", "countdown", "stopwatch", "unset", "session"];

    private static TimeShown Of(string kind) => kind switch { "alarm" => Alarm(), "ringing" => Ringing(), "countdown" => Countdown(), "unset" => Unset(), "session" => Unset() with { Name = "Focus", Actions = [] }, _ => Stopwatch() };

    private static TimePlan Card(TimeShown shown, double width, double height, bool hidden = false, bool bare = false, double scale = 1)
    {
        var barred = !hidden && width >= TimeFrameLayout.PanelWidth && height >= TimeFrameLayout.PanelHeight;
        return TimeFrameLayout.Lay(shown, width, height - (barred ? 30 : 0), Measures(barred, bare, scale));
    }

    [Theory]
    [InlineData(20, 20, TimeForm.Dot)]
    [InlineData(30, 800, TimeForm.Dot)]
    [InlineData(40, 20, TimeForm.Short)]
    [InlineData(80, 20, TimeForm.Line)]
    [InlineData(800, 20, TimeForm.Line)]
    [InlineData(60, 60, TimeForm.Mini)]
    [InlineData(300, 30, TimeForm.Thin)]
    [InlineData(300, 60, TimeForm.Row)]
    [InlineData(110, 100, TimeForm.Tile)]
    [InlineData(190, 400, TimeForm.Tile)]
    [InlineData(200, 120, TimeForm.Tile)]
    [InlineData(200, 130, TimeForm.Panel)]
    [InlineData(300, 130, TimeForm.Panel)]
    public void S21510_the_box_picks_the_form(double width, double height, TimeForm form) => Assert.Equal(form, Card(Alarm(), width, height).Form);

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S21510_every_part_is_whole_inside_and_clear_of_the_others_at_every_size(string kind)
    {
        var shown = Of(kind);
        foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true) })
        {
            for (var width = 20; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    var plan = Card(shown, width, height, hidden, bare);
                    var body = height - (!hidden && width >= 200 && height >= 130 ? 30 : 0);
                    var parts = Parts(plan);
                    var at = $"{kind} {width}x{height} hidden {hidden} bare {bare}";
                    foreach (var (what, box) in parts)
                    {
                        Assert.True(new[] { box.X, box.Y, box.Width, box.Height }.All(double.IsInteger), $"{at}: {what} {box} is no whole DIP");
                        Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= body, $"{at}: {what} {box} leaves the card");
                    }

                    for (var i = 0; i < parts.Count; i++)
                    {
                        for (var j = i + 1; j < parts.Count; j++)
                        {
                            Assert.False(Meet(parts[i].Box, parts[j].Box), $"{at}: {parts[i]} meets {parts[j]}");
                        }
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S21512_a_larger_card_never_draws_the_figure_smaller_nor_says_less(string kind)
    {
        var shown = Of(kind);
        for (var width = 200; width <= 800; width += 10)
        {
            for (var height = 130; height <= 800; height += 10)
            {
                var plan = Card(shown, width, height);
                foreach (var larger in new[] { Card(shown, width + 10, height), Card(shown, width, height + 10) })
                {
                    var at = $"{kind} {width}x{height}";
                    Assert.True(larger.Size >= plan.Size, $"{at}: the figure falls from {plan.Size} to {larger.Size}");
                    Assert.True(larger.Texts.Count(t => t.Part == TimePart.FactValue) >= plan.Texts.Count(t => t.Part == TimePart.FactValue), $"{at}: a fact goes");
                    Assert.True(larger.Stripped || !plan.Stripped, $"{at}: the strip goes");
                    Assert.True(larger.Rows is not null || plan.Rows is null, $"{at}: the rows go");
                }
            }
        }
    }

    /// <summary>
    /// What a card says of its widget, whatever the form words it as: its name (the title bar's from a panel on, there only where the user
    /// leaves it), its figure, when that is, a button. A card that only says a sentence has it, or the button that sets it up, for all of them.
    /// </summary>
    private static (bool Name, bool Figure, bool When, bool Buttons) Said(TimeShown shown, TimePlan plan, bool barred)
    {
        var sentence = shown.Says is not null && (plan.Buttons.Count > 0 || plan.Texts.Count > 0);
        return (sentence || plan.Form == TimeForm.Panel || plan.Texts.Any(t => t.Part == TimePart.Name),
            sentence || plan.Runs.Count > 0 || plan.Texts.Any(t => t.Part is TimePart.Figure or TimePart.Glyph),
            plan.Texts.Any(t => t.Part is TimePart.Context or TimePart.FactValue),
            plan.Buttons.Count > 0 || (barred && shown.Actions.Count > 0));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S21512_a_card_that_holds_another_says_all_that_one_says_in_every_form(string kind)
    {
        var shown = Of(kind);
        var faults = new List<string>();
        foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true) })
        {
            (bool Name, bool Figure, bool When, bool Buttons) At(int width, int height)
                => Said(shown, Card(shown, width, height, hidden, bare), !hidden && width >= TimeFrameLayout.PanelWidth && height >= TimeFrameLayout.PanelHeight);

            for (var width = 20; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    var small = At(width, height);
                    foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10) })
                    {
                        // Ringing, the buttons that answer it come before the words of when it stops.
                        var large = At(w, h);
                        if ((small.Name && !large.Name) || (small.Figure && !large.Figure) || (small.When && !large.When && (small.Buttons || shown.Answers.Count == 0)) || (small.Buttons && !large.Buttons))
                        {
                            faults.Add($"{width}x{height} {small} > {w}x{h} {large} hidden {hidden} bare {bare}");
                        }
                    }
                }
            }
        }

        Assert.True(faults.Count == 0, $"{kind}: {faults.Count}: {string.Join(" | ", faults.Take(12))}");
    }

    [Theory]
    [InlineData("alarm")]
    [InlineData("countdown")]
    public void S21512_every_word_a_card_says_of_when_a_larger_one_says_too(string kind)
    {
        var faults = new List<string>();
        foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true) })
        {
            var seen = new Dictionary<(int, int), string[]>();
            string[] At(int width, int height)
            {
                if (!seen.TryGetValue((width, height), out var said))
                {
                    said = [.. Card(Of(kind), width, height, hidden, bare).Texts.Where(t => t.Part is TimePart.Context or TimePart.FactValue).Select(t => t.Text)];
                    seen[(width, height)] = said;
                }

                return said;
            }

            for (var width = 20; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10) })
                    {
                        var large = string.Join(" | ", At(w, h));
                        faults.AddRange(At(width, height).SelectMany(t => t.Split(", ")).Select(p => p.StartsWith("in ", StringComparison.Ordinal) ? p[3..] : p)
                            .Where(p => !large.Contains(p, StringComparison.Ordinal)).Select(p => $"{width}x{height} '{p}' > {w}x{h} [{large}] hidden {hidden} bare {bare}"));
                    }
                }
            }
        }

        Assert.True(faults.Count == 0, $"{kind}: {faults.Count}: {string.Join(" / ", faults.Take(8))}");
    }

    [Fact]
    public void S21512_a_line_and_a_small_card_say_the_longer_word_where_it_is_whole_and_the_shorter_one_before_none()
    {
        var pomodoro = Stopwatch() with { Name = "Focus 2 of 4", ShortName = "Focus 2", Short = new("12:34"), Line = new TimePair(new("Focus"), new("12:34")), Mini = new TimePair(new("Focus 2"), new("12:34")) };
        string Name(int width, int height) => Assert.Single(Card(pomodoro, width, height).Texts, t => t.Part == TimePart.Name).Text;
        Assert.Equal("Focus", Name(80, 20));
        Assert.Equal("Focus 2", Name(200, 20));
        Assert.Equal("Focus 2", Name(600, 20));
        Assert.Equal("Focus 2", Name(60, 60));
        Assert.Equal("Focus", Name(40, 40));
        var before = 0;
        for (var width = 80; width <= 800; width++)
        {
            var name = Name(width, 20);
            Assert.True(name.Length >= before, $"{width}: {name}");
            before = name.Length;
        }
    }

    [Fact]
    public void S21513_a_high_tiles_answers_stand_apart_from_the_words_over_them()
    {
        var card = Card(Ringing(), 180, 150);
        var words = Assert.Single(card.Texts, t => t.Part == TimePart.Context).Box;
        Assert.All(card.Buttons, b => Assert.True(b.Box.Y - (words.Y + words.Height) >= FamilySpace.S2, $"{b.Box} under {words}"));
        for (var height = 90; height <= 300; height++)
        {
            var tile = Card(Ringing(), 180, height);
            if (tile.Texts.SingleOrDefault(t => t.Part == TimePart.Context) is { Box.Height: > 0 } said)
            {
                var foot = tile.Buttons.Max(b => b.Box.Y + b.Box.Height);
                Assert.True(height - foot >= tile.Buttons.Where(b => b.Box.Y + b.Box.Height == foot).Min(b => b.Box.Y) - (said.Box.Y + said.Box.Height), $"{height}: {foot}");
            }
        }
    }

    [Theory]
    [InlineData("alarm")]
    [InlineData("countdown")]
    public void S21514_a_high_tile_draws_the_whole_span_and_a_larger_card_never_goes_back_to_one_line(string kind)
    {
        var shown = Of(kind);
        Assert.True(Card(shown, 180, 150).Stripped);
        Assert.Equal(0, Card(shown, 180, 150).Running.Width);
        Assert.True(Card(shown, 171, 143).Stripped); // 180 by 150 at a scale of 1.05
        var faults = new List<string>();
        for (var height = 130; height <= 160; height++)
        {
            var from = Enumerable.Range(140, 121).FirstOrDefault(w => Card(shown, w, height).Stripped);
            faults.AddRange(Enumerable.Range(from, from > 0 ? 261 - from : 0).Where(w => !Card(shown, w, height).Stripped).Select(w => $"{w}x{height}"));
        }

        foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true) })
        {
            for (var width = 100; width <= 800; width += 10)
            {
                for (var height = 100; height <= 800; height += 10)
                {
                    var small = Card(shown, width, height, hidden, bare);
                    foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10) })
                    {
                        var large = Card(shown, w, h, hidden, bare);
                        if ((small.Stripped && !large.Stripped) || (small.Texts.Any(t => t.Part == TimePart.Tail) && !large.Texts.Any(t => t.Part == TimePart.Tail)))
                        {
                            faults.Add($"{width}x{height} > {w}x{h} hidden {hidden} bare {bare}");
                        }
                    }
                }
            }
        }

        Assert.True(faults.Count == 0, $"{kind}: {faults.Count}: {string.Join(" / ", faults.Take(8))}");
    }

    /// <summary>The words a card says of when, its facts and its context in pieces, and its strip.</summary>
    internal static List<string> Broken(string kind, Func<TimeShown> of)
    {
        var faults = new List<string>();
        foreach (var bare in new[] { false, true })
        {
            foreach (var hidden in new[] { false, true })
            {
                foreach (var scale in new[] { 1, 1.05, 1.25 })
                {
                    var seen = new Dictionary<(int, int), TimePlan>();
                    TimePlan At(int w, int h) => seen.TryGetValue((w, h), out var plan) ? plan : seen[(w, h)] = Card(of(), Math.Floor(w / scale), Math.Floor(h / scale), hidden, bare);
                    for (var width = 200; width <= 800; width += 10)
                    {
                        for (var height = 90; height <= 200; height += 5)
                        {
                            var (plan, at) = (At(width, height), $"{kind} {width}x{height} at {scale} hidden {hidden} bare {bare}");
                            foreach (var (w, h) in new[] { (width + 10, height), (width, height + 5) })
                            {
                                var larger = At(w, h);
                                if (plan.Stripped && !larger.Stripped && larger.Rows is null)
                                {
                                    faults.Add($"{at}: the strip goes at {w}x{h}");
                                }

                                if (plan.Texts.Any(t => t.Part == TimePart.FactValue) && !larger.Texts.Any(t => t.Part == TimePart.FactValue || (t.Part == TimePart.Context && of().Facts.All(f => t.Text.Contains(f.Value, StringComparison.OrdinalIgnoreCase)))))
                                {
                                    faults.Add($"{at}: the facts go at {w}x{h}");
                                }
                            }

                            if (plan.Form == TimeForm.Tile && Bare(of(), plan, Math.Floor(width / scale), Math.Floor(height / scale), bare) is { } fault)
                            {
                                faults.Add($"{at}: {fault}");
                            }
                        }
                    }
                }
            }
        }

        return faults;
    }

    /// <summary>What a tile at least twice as wide as its own block leaves out of the empty room beside it; null: nothing.</summary>
    private static string? Bare(TimeShown shown, TimePlan plan, double width, double height, bool bare)
    {
        var m = Measures(bare: bare);
        var side = bare ? 0 : FamilySpace.Inset;
        var said = plan.Texts.Where(t => t.Part is not (TimePart.Name or TimePart.Figure)).Select(t => t.Box).Concat(plan.Bars.Where(b => b.Part == TimePart.Strip).Select(b => b.Box)).Append(plan.Figure).ToList();
        var foot = plan.Buttons.Where(b => b.Box.Y > plan.Figure.Y).Select(b => b.Box);
        var end = Math.Max(said.Concat(foot).Max(b => b.X + b.Width), plan.Texts.Where(t => t.Part == TimePart.Name).Max(t => t.Box.X + t.Box.Width));
        var room = width - side - end - FamilySpace.S6;
        if (width < 2 * end || width < TimeFrameLayout.PanelWidth)
        {
            return null;
        }

        // What the panel of that width has no room for would go again as the card grows.
        var panels = new[] { false, true }.Select(hidden => Card(shown, width, TimeFrameLayout.PanelHeight, hidden, bare)).ToList();
        var strip = shown.Answers.Count > 0 || plan.Stripped || !panels.All(p => p.Stripped) ? null : shown.Strip?.Invoke(new TimeRoom(room, width, TimeFrameLayout.PanelHeight, false));

        // The two facts and the answers under them are 102 high with their insets: under that the answers come first.
        var facts = shown.Facts.Count > 0 && (shown.Answers.Count == 0 || height >= 102) && panels.All(p => p.Texts.Any(t => t.Part == TimePart.FactValue)) && !plan.Texts.Any(t => t.Part == TimePart.FactValue)
            && shown.Facts.Max(f => m.Wide(f.Label, FamilyType.CaptionSize, false) + FamilySpace.ColumnGap + m.Wide(f.Value, FamilyType.BodySize, false) + (f.Warning is null ? 0 : FamilyShape.Icon + FamilySpace.S1)) <= room;
        return strip is not null && TimeStripLayout.Stands(strip, room, m) ? $"the strip fits in the {room} beside" : facts ? $"the facts fit in the {room} beside" : null;
    }

    [Theory]
    [InlineData("alarm")]
    [InlineData("ringing")]
    [InlineData("countdown")]
    [InlineData("stopwatch")]
    public void S21519_no_card_leaves_the_room_beside_its_block_empty_at_any_scale(string kind)
    {
        var faults = Broken(kind, () => Of(kind));
        Assert.True(faults.Count == 0, $"{faults.Count}: {string.Join(" / ", faults.Take(10))}");
    }

    [Theory]
    [InlineData("alarm", 1.05)]
    [InlineData("alarm", 1.25)]
    [InlineData("countdown", 1.05)]
    [InlineData("countdown", 1.25)]
    [InlineData("ringing", 1.05)]
    public void S21519_a_card_of_300_by_130_is_said_from_side_to_side_at_a_larger_scale(string kind, double scale)
    {
        var (width, height) = (Math.Floor(300 / scale), Math.Floor(130 / scale));
        var card = Card(Of(kind), width, height);
        Assert.Equal(TimeForm.Tile, card.Form);
        Assert.Contains(card.Texts, t => t.Part is TimePart.FactValue or TimePart.StripLabel && t.Box.X + t.Box.Width >= width - FamilySpace.Inset - 40);
    }

    [Fact]
    public void S21518_a_ring_brings_its_ground_and_nothing_else_does()
    {
        var word = new TimeWord("6:45", ColourRole.Caution);
        Assert.Equal(ColourRole.CautionGround, (Ringing() with { Line = new TimePair(word, word) }).Plate);
        Assert.Null(Alarm().Plate);
        Assert.Null(Countdown().Plate);
    }

    [Fact]
    public void S21512_the_name_over_a_figure_takes_the_lines_word_before_it_is_cut()
    {
        var ringing = Ringing() with { Mini = new TimePair(new TimeWord("Ringing"), new TimeWord("6:45")), Line = new TimePair(new TimeWord("Now"), new TimeWord("6:45")) };
        Assert.Contains(Card(ringing, 60, 60).Texts, t => t.Text == "Ringing");
        Assert.Contains(Card(ringing, 60, 60, scale: 1.25).Texts, t => t.Text == "Now");
    }

    [Theory]
    [InlineData("ringing", 260, 80)]
    [InlineData("ringing", 260, 90)]
    [InlineData("ringing", 400, 100)]
    [InlineData("ringing", 200, 120)]
    [InlineData("ringing", 200, 130)]
    [InlineData("countdown", 190, 30)]
    [InlineData("countdown", 200, 30)]
    [InlineData("countdown", 200, 40)]
    public void S21512_a_ring_says_that_it_rings_beside_its_answers_and_a_countdown_its_day_beside_its_name(string kind, int width, int height)
    {
        var said = Said(Of(kind), Card(Of(kind), width, height), width >= TimeFrameLayout.PanelWidth && height >= TimeFrameLayout.PanelHeight);
        Assert.True(said is { Name: true, Figure: true, When: true }, $"{said}");
        Assert.Equal(kind == "ringing", said.Buttons);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S21512_every_text_is_on_a_step(string kind)
    {
        for (var width = 40; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 20)
            {
                var plan = Card(Of(kind), width, height);
                Assert.True(plan.Size is 0 or 14 or 20 or 28 or 40 or 68, $"{width}x{height}: {plan.Size}");
                Assert.All(plan.Texts.Where(t => !t.Glyph && plan.Form != TimeForm.Short), t => Assert.True(t.Size is 12 or 14, $"{width}x{height}: {t}"));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S21510_larger_text_still_keeps_the_parts_apart(string kind)
    {
        for (var width = 200; width <= 800; width += 20)
        {
            for (var height = 130; height <= 800; height += 20)
            {
                var parts = Parts(Card(Of(kind), width, height, scale: 1.5));
                for (var i = 0; i < parts.Count; i++)
                {
                    for (var j = i + 1; j < parts.Count; j++)
                    {
                        Assert.False(Meet(parts[i].Box, parts[j].Box), $"{kind} {width}x{height}: {parts[i]} meets {parts[j]}");
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData("6:45 AM", "6:45|\u2009AM")]
    [InlineData("06:45", "06:45")]
    [InlineData("3 d 5 h", "3|\u2009d\u00A0|5|\u2009h")]
    [InlineData("3d 5h 18m", "3|d\u00A0|5|h\u00A0|18|m")]
    [InlineData("3日5時間", "3|日|5|時間")]
    [InlineData("\u22122d", "\u22122|d")]
    [InlineData("88:88.8", "88:88.8")]
    [InlineData("2 days ago", "2|\u2009days\u00A0ago")]
    [InlineData("vor 2 Tagen", "vor\u00A0|2|\u2009Tagen")]
    [InlineData("Now", "Now")]
    [InlineData("", "")]
    public void S21511_the_digits_are_the_figure_and_the_words_its_unit(string sentence, string runs)
        => Assert.Equal(runs, string.Join('|', TimeFigure.Runs(sentence).Select(r => r.Text)));

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    [InlineData(Locale.Ja)]
    public void S21517_a_figure_says_a_length_as_the_app_does(Locale locale)
    {
        foreach (var (span, parts) in new[] { (new TimeSpan(3, 5, 18, 7), 3), (new TimeSpan(20, 3, 0), 2), (new TimeSpan(0, 12, 5), 2) })
        {
            var said = Formatting.Duration(locale, span, parts);
            Assert.Equal(said, string.Concat(TimeFigure.Runs(said).Select(r => r.Text)).Replace(TimeFigure.Space, ' ').Replace(TimeFigure.Narrow, ' '));
            Assert.Equal(TimeWords.Length(locale, new TimeSpan(20, 3, 0)), Formatting.Duration(locale, new TimeSpan(20, 3, 0), 2));
        }
    }

    [Fact]
    public void S21511_a_unit_is_marked_as_one()
        => Assert.Equal([true, false, true], TimeFigure.Runs("vor 2 Tagen").Select(r => r.Unit));

    [Fact]
    public void S21512_the_hero_step_waits_for_a_large_card()
    {
        Assert.Equal(40, Card(Alarm(), 390, 400).Size);
        Assert.Equal(40, Card(Alarm(), 400, 290).Size);
        Assert.Equal(68, Card(Alarm(), 400, 300).Size);
        Assert.Equal(68, Card(Alarm(), 800, 200).Size);
    }

    [Fact]
    public void S21513_a_row_has_its_buttons_from_260()
    {
        Assert.Empty(Card(Stopwatch(), 250, 60).Buttons);
        Assert.Equal(3, Card(Stopwatch(), 260, 60).Buttons.Count);
        Assert.Single(Card(Stopwatch(), 110, 100).Buttons);
    }

    [Theory]
    [InlineData(300, 3)]
    [InlineData(200, 3)]
    [InlineData(140, 1)]
    [InlineData(110, 1)]
    [InlineData(60, 0)]
    public void S21513_a_title_bars_three_buttons_give_way_together_before_the_title_is_cut(double card, int stand)
        => Assert.Equal(stand, TimeFrameLayout.BarButtons(card - 24, 72, 3));

    [Fact]
    public void S21513_a_wider_tile_never_has_a_shorter_name_nor_cuts_one_that_has_a_shorter_wording()
    {
        var pomodoro = Stopwatch() with { Name = "Focus 2 of 4", ShortName = "Focus 2", Mini = new TimePair(new TimeWord("Focus 2"), new TimeWord("12:34")) };
        foreach (var shown in new[] { pomodoro, Stopwatch() with { ShortName = "Lap 6" } })
        {
            foreach (var height in new[] { 90, 100, 120 })
            {
                var before = (Letters: 0, Buttons: 0);
                for (var width = 100; width <= 800; width += 2)
                {
                    var plan = Card(shown, width, height);
                    var name = Assert.Single(plan.Texts, t => t.Part == TimePart.Name);
                    var at = $"{shown.Name} {width}x{height}: {name.Text}, {plan.Buttons.Count} buttons";
                    Assert.True(name.Box.Width >= Math.Floor(Measures().Wide(name.Text, name.Size, name.Strong)), $"{at}: cut");
                    Assert.True(name.Text.Length >= before.Letters, $"{at}: shorter than one step narrower");
                    Assert.True(plan.Buttons.Count >= before.Buttons, $"{at}: a button goes");
                    before = (name.Text.Length, plan.Buttons.Count);
                }

                Assert.Equal((shown.Name.Length, 3), before);
            }
        }
    }

    [Fact]
    public void S21510_a_sentence_with_no_room_falls_to_the_line_and_never_to_the_lone_word()
    {
        var shown = Unset() with { Says = "Do not disturb is on until you turn it off", Name = "Focus", Actions = [], Line = new TimePair(new TimeWord("Focus"), new TimeWord("On")), Mini = new TimePair(new TimeWord("Focus"), new TimeWord("On")), Short = new TimeWord("On"), Tiny = new TimeWord("On") };
        foreach (var (width, height) in new[] { (80, 20), (90, 30), (100, 30), (120, 30), (100, 40) })
        {
            Assert.Equal(["Focus", "On"], Card(shown, width, height).Texts.Select(t => t.Text));
        }
    }

    [Fact]
    public void S21513_on_the_cards_edge_the_last_buttons_padding_is_the_bars_own()
    {
        // The title from the inset, a gap, three buttons: on a card the last one's padding stands in the inset, at the card's edge there is none.
        foreach (var (apart, chevron, most) in new[] { (false, false, 200 - 24 + 4), (true, false, 200), (false, true, 200 - 24 - 24 + 4), (true, true, 200 - 24 + 4) })
        {
            var title = most - 8 - (3 * 24);
            Assert.Equal(3, TimeFrameLayout.BarButtons(TimeFrameLayout.BarRoom(200, apart, chevron), title, 3));
            Assert.Equal(1, TimeFrameLayout.BarButtons(TimeFrameLayout.BarRoom(200, apart, chevron), title + 1, 3));
        }
    }

    [Fact]
    public void S21510_a_sentence_is_named_in_the_kinds_shorter_wording_before_its_name_is_cut()
    {
        var shown = Unset() with { Says = "On", Name = "Focus session until 11", ShortName = "Focus until 11", Actions = [], Line = new TimePair(new TimeWord("Focus"), new TimeWord("On")), Mini = new TimePair(new TimeWord("Do not disturb"), new TimeWord("On")) };
        var stood = new HashSet<string>();
        for (var width = 100; width <= 200; width += 2)
        {
            foreach (var name in Card(shown, width, 100, hidden: true).Texts.Where(t => t.Part == TimePart.Name))
            {
                Assert.True(name.Box.Width >= Math.Floor(Measures().Wide(name.Text, name.Size, name.Strong)), $"{width}: {name.Text} cut");
                stood.Add(name.Text);
            }
        }

        Assert.Superset(new HashSet<string> { "Focus", "Focus until 11", "Focus session until 11" }, stood);
    }

    [Fact]
    public void S21515_the_aside_goes_before_a_button_and_no_state_moves_one()
    {
        // "Stopwatch" beside three glyph buttons: running, "paused", "done".
        const double Title = 68;
        var stood = false;
        for (var card = 200; card <= 300; card++)
        {
            var room = card - 24;
            var buttons = TimeFrameLayout.BarButtons(room, Title, 3);
            Assert.Equal(3, buttons);
            foreach (var aside in new double[] { 0, 48, 36 })
            {
                var stands = TimeFrameLayout.BarAside(room, Title, aside, TimeFrameLayout.GlyphsWide(buttons));
                Assert.Equal(aside > 0 && Title + aside + 76 <= room, stands);
                stood |= stands;
            }
        }

        Assert.True(stood);
        Assert.False(TimeFrameLayout.BarAside(176, Title, 48, TimeFrameLayout.GlyphsWide(3)));
    }

    [Fact]
    public void S21513_no_title_is_cut_beside_more_than_one_button()
    {
        for (var room = 0; room <= 800; room++)
        {
            for (var title = 0; title <= 300; title += 10)
            {
                for (var count = 0; count <= 4; count++)
                {
                    var stand = TimeFrameLayout.BarButtons(room, title, count);
                    Assert.True(stand == count || stand is 0 or 1);
                    Assert.True(stand <= 1 || title + 8 + (24 * stand) - 4 <= room);
                    Assert.True(stand <= TimeFrameLayout.BarButtons(room + 1, title, count));
                }
            }
        }
    }

    [Fact]
    public void S21513_the_answers_stand_at_every_size_from_a_row_with_buttons_on()
    {
        for (var width = 260; width <= 800; width += 10)
        {
            for (var height = 50; height <= 400; height += 10)
            {
                Assert.Equal(2, Card(Ringing(), width, height).Buttons.Count(b => b.Answer));
            }
        }

        Assert.Equal(2, Card(Ringing(), 110, 100).Buttons.Count);
        Assert.Equal(2, Card(Ringing(), 200, 130).Buttons.Count);
    }

    [Fact]
    public void S21514_the_segments_fill_the_strip_with_their_shares()
    {
        var bars = TimeStripLayout.Bars([new(1), new(2, TimeTone.Past), new(1, TimeTone.Now, .5)], 12, 0, 108, 4, 4, TimePart.Strip).ToList();
        Assert.Equal([(12, 25), (41, 50), (41, 50), (95, 25), (95, 12)], bars.Select(b => ((int)b.Box.X, (int)b.Box.Width)));
        Assert.Equal(FamilyShape.SecondShade, bars[2].Opacity);
        Assert.Equal(1, bars[4].Opacity);
    }

    [Theory]
    [InlineData("alarm")]
    [InlineData("countdown")]
    [InlineData("stopwatch")]
    public void S21514_the_strip_stands_right_under_the_last_line_at_every_height(string kind)
    {
        foreach (var width in new[] { 110, 120, 160, 200, 240, 300, 400, 560, 800 })
        {
            for (var height = 30; height <= 800; height++)
            {
                var plan = Card(Of(kind), width, height);
                if (plan.Bars.Any(b => b.Part == TimePart.Strip) && plan.Bars.Where(b => b.Part == TimePart.Strip).Min(b => b.Box.X) > FamilySpace.Inset)
                {
                    // It stands beside the words, on their line ([S-21519]).
                    continue;
                }

                var bars = plan.Bars.Where(b => b.Part is TimePart.Strip or TimePart.Foot).Select(b => b.Box.Y).ToList();
                if (plan.Running.Width > 0)
                {
                    bars.Add(plan.Running.Y);
                }

                if (bars.Count == 0)
                {
                    continue;
                }

                var top = bars.Min();
                var over = plan.Texts.Where(t => t.Part is not (TimePart.StripLabel or TimePart.Tail or TimePart.Heading)).Select(t => t.Box).Concat(plan.Buttons.Select(b => b.Box)).Append(plan.Figure).Where(b => b.Y < top).Max(b => b.Y + b.Height);
                Assert.True(top - over is >= 2 and <= 12, $"{kind} {width}x{height}: {top - over} over the strip");
                Assert.True(plan.Form != TimeForm.Panel || top - over >= 8, $"{kind} {width}x{height}: {top - over} under the facts");
                Assert.All(plan.Buttons, b => Assert.True(b.Box.Y + b.Box.Height <= top || b.Box.Y > top));
            }
        }
    }

    [Fact]
    public void S21514_a_row_too_low_for_text_and_line_has_no_line()
    {
        Assert.Equal(0, Card(Countdown(), 300, 30).Running.Width);
        Assert.True(Card(Countdown(), 300, 40).Running.Width > 0);
        var low = Card(Countdown(), 200, 130);
        Assert.True(low.Running.Width > 0);

        // One line for two facts: it says both, as the smaller tile does.
        Assert.Equal("Sat, Dec 26, 4:00 PM", Assert.Single(low.Texts, t => t.Part is TimePart.FactValue or TimePart.Context).Text);
    }

    [Fact]
    public void S21510_the_facts_are_one_group_beside_the_figure()
    {
        foreach (var width in new[] { 300, 400, 550, 800 })
        {
            var plan = Card(Countdown() with { LongFigure = null, Widest = "3 d 5 h" }, width, 200);
            var facts = plan.Texts.Where(t => t.Part is TimePart.FactLabel or TimePart.FactValue).Select(t => t.Box).ToList();
            var start = facts.Min(b => b.X);
            Assert.InRange(start - plan.Figure.X - plan.Figure.Width, 24, 25);
            Assert.True(facts.Max(b => b.X + b.Width) - start <= 240);
        }
    }

    [Fact]
    public void S21510_a_transparent_card_cuts_no_name_its_card_says_whole()
    {
        var shown = Unset() with { Says = null, Figure = "17:42", Name = "Focus session", ShortName = "Focus", Short = new TimeWord("17:42"), Tiny = new TimeWord("17"), Line = new TimePair(new TimeWord("Focus"), new TimeWord("17:42")), Mini = new TimePair(new TimeWord("Focus"), new TimeWord("17:42")), Actions = [] };
        for (var width = 60; width <= 400; width += 2)
        {
            foreach (var height in new[] { 20, 30, 40, 60, 100, 120 })
            {
                bool Cut(bool bare) => Card(shown, width, height, bare: bare).Texts.Any(t => t.Part == TimePart.Name && t.Box.Width < Measures().Wide(t.Text, t.Size, t.Strong));
                Assert.True(Cut(bare: false) || !Cut(bare: true), $"{width}x{height}");
            }
        }
    }

    [Fact]
    public void S21514_labels_take_the_longest_wording_that_stays_apart()
    {
        var strip = Countdown().Strip!(default)!;
        Assert.Equal("Mon 21", TimeStripLayout.Labels(strip, 0, 0, 400, Measures()).First().Text);
        Assert.Equal("Mo", TimeStripLayout.Labels(strip, 0, 0, 180, Measures()).First().Text);
    }

    [Fact]
    public void S21514_labels_in_the_way_go_and_the_last_one_stays()
    {
        var strip = Countdown().Strip!(default)!;
        for (var width = 20; width <= 400; width++)
        {
            var labels = TimeStripLayout.Labels(strip, 0, 0, width, Measures()).ToList();
            Assert.Contains(labels[^1].Text, new[] { "Mon 26", "Sa" });
            Assert.True(labels.Zip(labels.Skip(1)).All(p => p.First.Box.X + p.First.Box.Width + 4 <= p.Second.Box.X), $"at {width}");
        }
    }

    [Fact]
    public void S21516_rows_stand_whole_and_never_one_alone()
    {
        for (var height = 130; height <= 800; height += 2)
        {
            if (Card(Alarm(), 300, height).Rows is { } rows)
            {
                Assert.True(rows.Count >= 2);
                Assert.Equal((rows.Heading ? 20 : 0) + (30 * rows.Count), rows.Box.Height);
                Assert.True(!rows.Heading || rows.Count >= 3);
            }
        }

        Assert.NotNull(Card(Alarm(), 300, 200).Rows);
        Assert.True(Card(Alarm(), 560, 200).Columns);
    }

    [Fact]
    public void S21510_a_sentence_card_says_it_whole_beside_or_over_its_button()
    {
        foreach (var (width, height) in new[] { (300, 30), (300, 60), (200, 100), (300, 130), (160, 100) })
        {
            var plan = TimeFrameLayout.Lay(Unset(), width, height, Measures());
            Assert.Contains(plan.Texts, t => t.Part == TimePart.Sentence);
            Assert.Single(plan.Buttons);
            Assert.Equal(0, plan.Size);
        }
    }

    [Fact]
    public void S21516_a_table_stands_from_its_heading_and_one_row_and_else_the_strip_it_replaces()
    {
        var shown = Stopwatch() with
        {
            Strip = _ => new TimeStrip([new(1, TimeTone.Past), new(1, TimeTone.Now)], []),
            Rows = _ => TimeRows.Own(6) with { ForStrip = true },
        };
        for (var height = 130; height <= 400; height++)
        {
            foreach (var width in new[] { 200, 300, 400 })
            {
                var plan = Card(shown, width, height);
                var strip = plan.Bars.Any(b => b.Part == TimePart.Strip) || plan.Bars.Any(b => b.Part == TimePart.Foot);
                Assert.True(plan.Rows is not null ^ strip || shown.Foot.Count == 0, $"{width}x{height}");
                Assert.True(plan.Rows is not { } rows || (rows.Count >= 1 && rows.Box.Height == 20 + (30 * rows.Count)), $"{width}x{height}");
            }
        }

        Assert.Equal(1, Card(shown, 200, 200).Rows!.Value.Count);
        Assert.Null(Card(shown, 500, 130).Rows);
        Assert.Contains(Card(shown, 500, 130).Bars, b => b.Part == TimePart.Strip);
    }

    [Fact]
    public void S21516_a_table_has_a_heading_only_where_it_draws_one()
    {
        TimePlan With(bool headed) => Card(Stopwatch() with { Rows = _ => TimeRows.Own(4, headed) }, 300, 300);
        Assert.Equal(20, With(true).Rows!.Value.Over);
        Assert.Equal(0, With(false).Rows!.Value.Over);
        Assert.Equal(120, With(false).Rows!.Value.Box.Height);
    }

    private static List<(string What, GraphBox Box)> Parts(TimePlan plan)
    {
        List<(string, GraphBox)> parts = [.. plan.Texts.Select(t => ($"{t.Part} {t.Text}", t.Box)), .. plan.Bars.Where(b => !b.Fill).Select(b => ($"{b.Part}", b.Box)), .. plan.Buttons.Select(b => ($"button {b.Index}", b.Box))];
        if (plan.Size > 0)
        {
            parts.Add(("figure", plan.Figure));
        }

        if (plan.Running.Width > 0)
        {
            parts.Add(("running", plan.Running));
        }

        if (plan.Rows is { } rows)
        {
            var over = plan.Listed is { Table: 0 } ? rows.Over : 0;
            parts.Add(("rows", rows.Box with { Y = rows.Box.Y + over, Height = rows.Box.Height - over }));
        }

        return parts;
    }

    private static bool Meet(GraphBox a, GraphBox b)
        => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
}
