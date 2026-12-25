using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-21050]..[S-21055] [S-21061] [S-21065] Where everything on a power button's card stands, walked over every size a card can
/// have: a larger card never says less, everything on a whole DIP, inside the card, off each other, the same room left and right.
/// </summary>
public sealed class PressLayoutTests
{
    /// <summary>About Segoe UI's widths, a shade wide.</summary>
    private static readonly PressMeasures Ruler = new((text, step) => Math.Ceiling(text.Length * (step == PressStep.Body ? 7.1 : 6.1 * PressMeasures.StepOf(step).FontSize / PressMeasures.StepOf(PressStep.Caption).FontSize)));

    private static IEnumerable<double> Sides => [.. Enumerable.Range(0, 45).Select(i => 20.0 + (10 * i)), 590, 600, 610, 700, 790, 800];

    private static readonly PowerFeeds Power = new(new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221)), TimeSpan.FromHours(53), ["Microsoft Edge and 2 more", "Edge and 2 more", "3 apps"]);

    /// <summary>Every card a power button can show in English, by name.</summary>
    private static IEnumerable<(string Name, PressCard Card)> Cards()
    {
        foreach (var action in PowerActionRules.All)
        {
            // The states the action has: display off never arms, and only hibernate can be missing.
            foreach (var look in Enum.GetValues<PowerLook>().Where(l => (l != PowerLook.Armed || PowerActionRules.NeedsArming(action)) && (l != PowerLook.Unavailable || !PowerActionRules.Available(action, canHibernate: false))))
            {
                yield return ($"{action} {look}", PowerButtonFacts.Card(Locale.En, action, look, PowerOutcome.Error(5), Power));
            }
        }
    }

    private static IEnumerable<(string Name, PressCard Card, Func<double, double, PressPlan> Plan)> Plans()
    {
        foreach (var (name, card, m) in Cards().SelectMany(c => new[] { (c.Name, c.Card, Ruler), ("transparent " + c.Name, c.Card, Ruler with { Bare = true }) }))
        {
            yield return (name, card, (w, h) => PressLayout.Of(card, w, h, m));
        }
    }

    private static IEnumerable<(string Part, GraphBox Box)> Parts(PressPlan plan)
    {
        if (plan.Mark is { } mark)
        {
            yield return ("glyph", mark);
        }

        if (plan.Name is { } name)
        {
            yield return ("name", name.Box);
        }

        if (plan.Fact is { } fact)
        {
            yield return ("fact", fact.Box);
        }

        if (plan.Rows is { } rows)
        {
            yield return ("rows", rows);
        }
    }

    [Fact]
    public void S21050_everything_stands_on_a_whole_dip_inside_the_card_and_off_each_other()
    {
        var wrong = new List<string>();
        foreach (var (name, _, of) in Plans())
        {
            foreach (var w in Sides)
            {
                foreach (var h in Sides)
                {
                    var parts = Parts(of(w, h)).ToList();
                    foreach (var (part, box) in parts)
                    {
                        if (box.X < 0 || box.Y < 0 || box.X + box.Width > w || box.Y + box.Height > h || box.X % 1 != 0 || box.Y % 1 != 0)
                        {
                            wrong.Add($"{name} {w}x{h}: {part} {box}");
                        }
                    }

                    for (var i = 0; i < parts.Count; i++)
                    {
                        for (var j = i + 1; j < parts.Count; j++)
                        {
                            var (a, b) = (parts[i].Box, parts[j].Box);
                            if (a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height)
                            {
                                wrong.Add($"{name} {w}x{h}: {parts[i].Part} on {parts[j].Part}");
                            }
                        }
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}\n" + string.Join('\n', wrong.Take(25)));
    }

    /// <summary>What a plan's drawn words say of its card: a name or a wording says all the shorter ones do, a row the line says already counts.</summary>
    private static IEnumerable<string> Drawn(PressCard card, PressPlan plan)
    {
        var fact = plan.Fact?.Text.Replace('\n', ' ');
        if (plan.Name?.Text.Replace('\n', ' ') is { } name)
        {
            for (var rank = card.Names.Ways.Where(w => w.Text == name && (w.Tail is null || w.Tail == fact)).Min(w => w.Rank); rank <= 5; rank++)
            {
                yield return $"the name ({rank})";
            }
        }

        if (fact is not null && card.Names.Ways.All(w => w.Tail != fact))
        {
            var wording = card.Facts.Words.TakeWhile(w => w.Text != fact).Count();
            Assert.True(wording < card.Facts.Words.Count, $"\"{fact}\" is no wording of the card's");
            yield return "a fact";
            for (var i = card.Facts.RowsSay && plan.RowsShown.Count > 0 ? 0 : wording; i < card.Facts.Words.Count; i++)
            {
                yield return $"wording {i}";
            }

            foreach (var row in wording == 0 && card.Facts.Brief > 0 ? card.Facts.Rows.Take(card.Facts.Said) : [])
            {
                yield return row.Name;
            }
        }

        foreach (var row in plan.RowsShown)
        {
            // A label says all its shorter ways do.
            foreach (var said in card.Facts.Rows.Single(r => r.Names.Contains(row.Name)).Names.SkipWhile(n => n != row.Name))
            {
                yield return said;
            }
        }
    }

    [Fact]
    public void S21051_a_larger_card_never_says_less()
    {
        foreach (var (name, card, of) in Plans())
        {
            BoxWalk.Contain(name, (w, h) => Drawn(card, of(w, h)));
        }
    }

    [Fact]
    public void S21056_every_word_drawn_has_its_room()
    {
        foreach (var (name, card, of) in Plans())
        {
            foreach (var w in Sides)
            {
                foreach (var h in Sides)
                {
                    var plan = of(w, h);
                    foreach (var text in new[] { plan.Name, plan.Fact }.OfType<PressText>())
                    {
                        var lines = text.Text.Split('\n');
                        Assert.Equal(text.Lines, lines.Length);
                        Assert.All(lines, l => Assert.True(Ruler.Width(l, text.Step) <= text.Box.Width, $"{name} {w}x{h}: {l}"));
                    }
                }
            }
        }
    }

    [Fact]
    public void S21051_a_line_a_tile_and_a_row_keep_the_same_room_left_and_right_and_none_on_a_transparent_card()
    {
        foreach (var (name, card) in Cards())
        {
            foreach (var (w, h) in new[] { (110.0, 100.0), (150, 120), (300, 30), (300, 60), (300, 130), (400, 300) })
            {
                foreach (var bare in new[] { false, true })
                {
                    var inset = bare ? 0 : FamilySpace.Inset;
                    var plan = PressLayout.Of(card, w, h, Ruler with { Bare = bare });
                    Assert.Equal((name, inset), (name, Parts(plan).Where(p => p.Part != "rows").Min(p => p.Box.X)));
                    Assert.True(Parts(plan).Where(p => p.Part != "rows").Max(p => p.Box.X + p.Box.Width) <= w - inset, $"{name} {w}x{h}");
                    if (plan.Rows is { } rows)
                    {
                        // The rows keep their own sides (FactRows).
                        Assert.Equal((0, w), (rows.X, rows.Width));
                    }
                }
            }
        }
    }

    private static PressCard Button(PowerAction action, PowerLook look = PowerLook.Rest) => PowerButtonFacts.Card(Locale.En, action, look, PowerOutcome.Error(5), Power);

    [Fact]
    public void S21067_a_glyph_is_the_icons_size_and_smaller_only_in_a_mark_under_its_own()
    {
        Assert.Equal((16, 16, 8), (PressLayout.Glyph(new(0, 0, 20, 16)), PressLayout.Glyph(new(0, 0, 16, 16)), PressLayout.Glyph(new(0, 0, 20, 8))));
    }

    [Fact]
    public void S21069_the_rows_stand_in_halves_only_where_every_value_is_as_whole_as_in_one_column()
    {
        foreach (var action in PowerActionRules.All)
        {
            var row = Button(action).Facts.Rows[0];
            if (row.Shorter.Count == 0)
            {
                continue;
            }

            foreach (var h in new[] { 100, 130, 200, 400 })
            {
                for (var w = 400; w <= 800; w += 10)
                {
                    var shown = PressLayout.Of(Button(action), w, h, Ruler).RowsShown[0];
                    Assert.Equal((w, h, row.Name, row.Values[0].Text), (w, h, shown.Name, shown.Values[0].Text));
                }
            }

            Assert.Equal(0, PressLayout.Of(Button(action), 600, 100, Ruler).Rows!.Value.X);
            Assert.Equal(400, PressLayout.Of(Button(action), 800, 100, Ruler).Rows!.Value.X);
        }
    }

    [Fact]
    public void S21067_under_100_wide_one_object_in_the_middle_and_from_there_on_everything_at_the_left_inset()
    {
        foreach (var (name, _, of) in Plans())
        {
            var inset = name.StartsWith("transparent", StringComparison.Ordinal) ? 0 : FamilySpace.Inset;
            foreach (var (w, h) in from w in Sides from h in Sides select (w, h))
            {
                var plan = of(w, h);
                var texts = new[] { plan.Name, plan.Fact }.OfType<PressText>().ToList();
                var parts = Parts(plan).Where(p => p.Part != "rows").Select(p => p.Box).ToList();
                if (w >= 100 && plan.Name is not null)
                {
                    Assert.All(texts, t => Assert.False(t.Centred, $"{name} {w}x{h}: {t.Text} is centred"));
                    Assert.True(parts.Min(b => b.X) == inset, $"{name} {w}x{h}: begins at {parts.Min(b => b.X)}");
                }
                else if (h >= 60)
                {
                    Assert.All(texts, t => Assert.True(t.Centred, $"{name} {w}x{h}: {t.Text} is not centred"));
                }

                // Nothing nearer to the top or the foot than 4 from the height on that holds a name under a mark (a bare glyph alone is centred in the whole card).
                if (h >= 50 && plan.Name is not null)
                {
                    Assert.True(parts.Min(b => b.Y) >= Math.Min(4, inset == 0 && w >= 100 ? 0 : 4) && parts.Max(b => b.Y + b.Height) <= h - 4, $"{name} {w}x{h}: {parts.Min(b => b.Y)}..{parts.Max(b => b.Y + b.Height)}");
                }
            }
        }
    }

    [Fact]
    public void S21067_a_failure_stands_where_its_neighbours_does()
    {
        foreach (var action in PowerActionRules.All)
        {
            var plan = PressLayout.Of(Button(action, PowerLook.Failed), 160, 60, Ruler);
            Assert.Equal((new GraphBox(12, 22, 16, 16), 36.0, 0), (plan.Mark!.Value, plan.Name!.Box.X, plan.Rank));
        }
    }

    [Fact]
    public void S21069_a_wider_card_never_says_a_shorter_label_or_value()
    {
        foreach (var action in PowerActionRules.All)
        {
            foreach (var bare in new[] { false, true })
            {
                var row = Button(action).Facts.Rows[0];
                var (label, value) = (int.MaxValue, int.MaxValue);
                for (var w = 160.0; w < 600; w++)
                {
                    if (PressLayout.Of(Button(action), w, 100, Ruler with { Bare = bare }).RowsShown is not [var shown] || !row.Names.Contains(shown.Name) || row.Shorter.Count == 0)
                    {
                        continue;
                    }

                    var (l, v) = (row.Names.ToList().IndexOf(shown.Name), row.Values.Select(x => x.Text).ToList().IndexOf(shown.Values[0].Text));
                    Assert.True(l <= label && v <= value, $"{action} {w}: {shown.Name} / {shown.Values[0].Text}");
                    (label, value) = (l, v);
                }
            }
        }

        // The value gives way first.
        PressPlan Of(double w) => PressLayout.Of(Button(PowerAction.Shutdown), w, 100, Ruler);
        Assert.Equal(("Will stop playing", "Microsoft Edge and 2 more"), (Of(400).RowsShown[0].Name, Of(400).RowsShown[0].Values[0].Text));
        Assert.Equal(("Will stop playing", "Edge and 2 more"), (Of(300).RowsShown[0].Name, Of(300).RowsShown[0].Values[0].Text));
        Assert.Equal(("Will stop playing", "3 apps"), (Of(220).RowsShown[0].Name, Of(220).RowsShown[0].Values[0].Text));
    }

    [Fact]
    public void S21061_a_power_buttons_glyph_stands_bare_and_a_low_card_from_100_wide_says_its_name()
    {
        PressPlan Of(PowerAction action, double w, double h) => PressLayout.Of(Button(action), w, h, Ruler);

        // Beside its name on a low card a bare glyph keeps 6.
        foreach (var (w, h, gap) in new[] { (100.0, 30.0, 6.0), (100, 20, 6) })
        {
            var low = PressLayout.Of(Button(PowerAction.Shutdown, PowerLook.Failed), w, h, new PressMeasures((text, step) => text.Length * (step == PressStep.Body ? 7.4 : 5.9)));
            Assert.Equal(("Shut down", gap), (low.Name!.Text, low.Name.Box.X - low.Mark!.Value.X - low.Mark.Value.Width));
        }

        Assert.Equal(new GraphBox(12, 20, 16, 16), Of(PowerAction.Lock, 110, 100).Mark!.Value);
        Assert.Equal((new GraphBox(12, 22, 16, 16), 36.0), (Of(PowerAction.Lock, 300, 60).Mark!.Value, Of(PowerAction.Lock, 300, 60).Name!.Box.X));

        // A name too long for a small card on two lines, or its short one.
        Assert.Equal(("Shut\ndown", 2), (Of(PowerAction.Shutdown, 50, 60).Name!.Text, Of(PowerAction.Shutdown, 50, 60).Name!.Lines));
        Assert.Equal("Display\noff", Of(PowerAction.ScreenOff, 60, 60).Name!.Text);
        Assert.Equal("Display", Of(PowerAction.ScreenOff, 50, 50).Name!.Text);
        Assert.Equal("Display off", Of(PowerAction.ScreenOff, 110, 100).Name!.Text);
    }

    /// <summary>
    /// [S-23971] Regression (owner, 2026-12-25: "some of the small power buttons in my gallery show a text, they should all show an
    /// icon"): "Lock" and "Sleep" fitted a card of 4 cells and stood there instead of their glyphs.
    /// </summary>
    [Fact]
    public void S23971_a_row_of_small_power_buttons_is_a_row_of_glyphs_of_one_size_in_one_place()
    {
        foreach (var (name, _, of) in Plans())
        {
            var runs = name.EndsWith("Armed", StringComparison.Ordinal);
            for (var w = 20; w < 100; w += 5)
            {
                for (var h = 20; h < 50; h += 5)
                {
                    var plan = of(w, h);
                    Assert.True(plan is { Name: null, Fact: null, Mark: not null }, $"{name} {w}x{h}: \"{plan.Name?.Text}\"");

                    // Armed, the line that runs out stands under it.
                    Assert.Equal((name, new GraphBox(0, 0, w, runs && h < 30 ? h - 3 : h), runs), (name, plan.Mark!.Value, plan.Run is not null));
                    Assert.Equal(16, PressLayout.Glyph(plan.Mark.Value));
                }
            }
        }
    }

    [Fact]
    public void S23971_every_power_button_of_every_size_shows_its_glyph()
    {
        foreach (var (name, _, of) in Plans())
        {
            Assert.All(from w in Sides from h in Sides select (w, h), s => Assert.True(of(s.w, s.h).Mark is not null, $"{name} {s.w}x{s.h}"));
        }

        // Armed and as high as a button that shows its name, it still asks in words where they fit.
        Assert.Equal("Again?", PressLayout.Of(Button(PowerAction.Shutdown, PowerLook.Armed), 80, 50, Ruler).Name!.Text);
    }

    [Fact]
    public void S21065_no_word_lies_on_the_running_line()
    {
        foreach (var action in PowerActionRules.All.Where(PowerActionRules.NeedsArming))
        {
            foreach (var bare in new[] { false, true })
            {
                for (var w = 20; w <= 400; w += 10)
                {
                    for (var h = 20; h <= 200; h += 10)
                    {
                        var plan = PressLayout.Of(Button(action, PowerLook.Armed), w, h, Ruler with { Bare = bare });
                        if (plan.Run is { } run && (plan.Fact ?? plan.Name) is { } last)
                        {
                            Assert.True(last.Box.Y + last.Box.Height <= run.Y, $"{action} {w}x{h} bare {bare}: words to {last.Box.Y + last.Box.Height}, the line at {run.Y}");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S21064_armed_it_asks_again_in_the_words_the_card_holds_and_its_line_runs_at_the_foot()
    {
        PressPlan Of(double w, double h) => PressLayout.Of(Button(PowerAction.Shutdown, PowerLook.Armed), w, h, Ruler);

        Assert.Equal(("Click again to shut down", "Closes all apps"), (Of(300, 60).Name!.Text, Of(300, 60).Fact!.Text));
        Assert.Equal(("Click again", "to shut down"), (Of(110, 100).Name!.Text, Of(110, 100).Fact!.Text));
        Assert.Equal(("Click again", "Click again to shut down"), (Of(130, 30).Name!.Text, Of(200, 30).Name!.Text));
        Assert.Equal("Again?", Of(60, 60).Name!.Text);

        Assert.Equal(new GraphBox(12, 52, 276, 2), Of(300, 60).Run!.Value);
        Assert.Equal(new GraphBox(12, 26, 276, 2), Of(300, 30).Run!.Value);

        // A low card: under the glyph, which moves up for it; none under a word.
        Assert.Equal((new GraphBox(6, 18, 8, 2), 17.0), (Of(20, 20).Run!.Value, Of(20, 20).Mark!.Value.Height));
        Assert.Null(Of(120, 20).Run);
        Assert.Null(PressLayout.Of(Button(PowerAction.Shutdown), 300, 60, Ruler).Run);
    }
}
