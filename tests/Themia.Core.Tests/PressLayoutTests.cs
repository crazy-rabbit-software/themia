using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-21050]..[S-21055] [S-21061] [S-21065] Where everything on a quick toggle's and a power button's card stands, walked over every size a card can
/// have: a larger card never says less, everything on a whole DIP, inside the card, off each other, the same room left and right.
/// </summary>
public sealed class PressLayoutTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 14, 9, 30, 0, TimeSpan.FromHours(2));

    /// <summary>About Segoe UI's widths, a shade wide.</summary>
    private static readonly PressMeasures Ruler = new((text, step) => Math.Ceiling(text.Length * (step == PressStep.Body ? 7.1 : 6.1 * PressMeasures.StepOf(step).FontSize / PressMeasures.StepOf(PressStep.Caption).FontSize)));

    private static IEnumerable<double> Sides => [.. Enumerable.Range(0, 45).Select(i => 20.0 + (10 * i)), 590, 600, 610, 700, 790, 800];

    private static readonly PowerFeeds Power = new(new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221)), TimeSpan.FromHours(53), ["Microsoft Edge and 2 more", "Edge and 2 more", "3 apps"]);

    private static readonly ToggleFeeds Feeds = new(
        new ThroughputSample(1, 1, [new InterfaceRate("w", "Wi-Fi", 3_500_000, 290_000, 1, 1, AdapterMedium.Wireless, LinkBitsPerSecond: 1_201_000_000)], 1, 1),
        new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221)),
        new BluetoothSnapshot(BluetoothStatus.Ok, [new("Mouse", "m", true, BluetoothDeviceKind.Mouse, 64), new("Slim Pen 2", "p", true, BluetoothDeviceKind.Pen, 18), new("Keyboard", "k", true, BluetoothDeviceKind.Keyboard, 46)]));

    /// <summary>Every card either kind can show in English, by name.</summary>
    private static IEnumerable<(string Name, PressCard Card)> Cards()
    {
        foreach (var toggle in QuickToggleRules.All)
        {
            foreach (var (reading, look, refused) in new[]
            {
                (ToggleReading.Of(true), ToggleLook.On, false), (ToggleReading.Of(false), ToggleLook.Off, false), (ToggleReading.Of(false), ToggleLook.Off, true),
                (ToggleReading.Pending, ToggleLook.Unknown, false), (ToggleReading.Blocked(ToggleBlock.NoHardware), ToggleLook.Unavailable, false),
            })
            {
                yield return ($"{toggle} {look} {refused}", QuickToggleFacts.Card(Locale.En, toggle, reading, look, refused, Feeds, Now));
            }
        }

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
            if (card.Disc)
            {
                yield return ($"switch {name}", card, (w, h) => SwitchLayout.Of(card, able: !name.Contains("Unavailable", StringComparison.Ordinal), refused: name.EndsWith("True", StringComparison.Ordinal), w, h, m));
            }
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

        if (plan.Switch is { } toggle)
        {
            yield return ("switch", toggle);
        }

        if (plan.Warning is { } warning)
        {
            yield return ("warning", warning);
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

        if (plan.Switch is not null)
        {
            yield return "the switch";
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

    /// <summary>[S-21056] The same card as its live values run: from the shortest to the widest, every box keeps its parts.</summary>
    [Fact]
    public void S21056_no_live_value_changes_a_cards_form()
    {
        static ToggleFeeds Link(long bits) => new(new ThroughputSample(1, 1, [new InterfaceRate("w", "Wi-Fi", 1, 1, 1, 1, AdapterMedium.Wireless, LinkBitsPerSecond: bits)], 1, 1));
        static ToggleFeeds Charge(int percent) => new(Battery: new BatteryPower(true, percent, false, false, TimeSpan.FromMinutes(221)));
        static PressCard On(QuickToggle toggle, ToggleDetail? detail = null, ToggleFeeds? feeds = null)
            => QuickToggleFacts.Card(Locale.En, toggle, ToggleReading.Of(true, detail), ToggleLook.On, false, feeds ?? ToggleFeeds.None, Now);

        foreach (var (a, b) in new[]
        {
            (On(QuickToggle.Wifi, feeds: Link(1_000_000_000)), On(QuickToggle.Wifi, feeds: Link(866_700_000))),
            (On(QuickToggle.EnergySaver, new() { HighSavings = true }, Charge(7)), On(QuickToggle.EnergySaver, new() { HighSavings = true }, Charge(100))),
            (On(QuickToggle.NightLight, new() { Since = Now.AddHours(-1) }), On(QuickToggle.NightLight, new() { Since = Now.AddHours(-10) })),
            (On(QuickToggle.NightLight, new() { Since = Now.AddHours(-1) }), On(QuickToggle.NightLight, new() { Since = Now.AddDays(-9) })),
            (On(QuickToggle.Sound, new() { Level = 0.05, Device = "TV" }), On(QuickToggle.Sound, new() { Level = 1, Device = "Headphones of a very long name" })),
        })
        {
            foreach (var layout in new Func<PressCard, double, double, PressPlan>[] { (c, w, h) => PressLayout.Of(c, w, h, Ruler), (c, w, h) => SwitchLayout.Of(c, true, false, w, h, Ruler) })
            {
                foreach (var w in Sides)
                {
                    foreach (var h in Sides)
                    {
                        var (one, other) = (layout(a, w, h), layout(b, w, h));
                        Assert.Equal((a.Names.Ways[0].Text, w, h, one.Name?.Text, one.Rung, one.RowsShown.Count, one.Switch), (b.Names.Ways[0].Text, w, h, other.Name?.Text, other.Rung, other.RowsShown.Count, other.Switch));
                    }
                }
            }
        }
    }

    [Fact]
    public void S21056_only_the_name_the_pc_gave_is_cut_and_the_rest_of_the_sentence_stands()
    {
        var card = QuickToggleFacts.Card(Locale.En, QuickToggle.Sound, ToggleReading.Of(true, new() { Level = 0.62, Device = "Realtek High Definition Audio" }), ToggleLook.On, false, ToggleFeeds.None, Now);
        var fact = PressLayout.Of(card, 230, 60, Ruler).Fact!.Text;
        Assert.StartsWith("Realtek", fact, StringComparison.Ordinal);
        Assert.EndsWith("\u2026 at 62%", fact, StringComparison.Ordinal);
        Assert.Equal("At 62%", PressLayout.Of(card, 160, 60, Ruler).Fact!.Text);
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

    [Fact]
    public void S21051_the_two_halves_of_a_transparent_card_keep_the_room_between_them()
    {
        foreach (var bare in new[] { false, true })
        {
            var plan = SwitchLayout.Of(Wifi, able: true, refused: false, 800, 200, Ruler with { Bare = bare });
            var inset = bare ? 0 : FamilySpace.Inset;
            Assert.Equal((2 * FamilySpace.Inset, 800.0), (plan.Rows!.Value.X + inset - plan.Switch!.Value.X - plan.Switch.Value.Width, plan.Rows.Value.X + plan.Rows.Value.Width));
        }
    }

    [Fact]
    public void S21045_a_line_over_the_row_of_the_lowest_battery_does_not_say_it_again()
    {
        var card = QuickToggleFacts.Card(Locale.En, QuickToggle.Bluetooth, ToggleReading.Of(true), ToggleLook.On, false, Feeds, Now);
        Assert.Equal("3 connected, lowest 18%", PressLayout.Of(card, 300, 60, Ruler).Fact!.Text);
        var rows = PressLayout.Of(card, 300, 130, Ruler);
        Assert.Equal(("3 connected", "Slim Pen 2"), (rows.Fact!.Text, rows.RowsShown[0].Name));
    }

    private static PressCard Wifi => QuickToggleFacts.Card(Locale.En, QuickToggle.Wifi, ToggleReading.Of(true), ToggleLook.On, false, Feeds, Now);

    [Fact]
    public void S21051_the_forms_of_a_round_toggle()
    {
        PressPlan Of(double w, double h) => PressLayout.Of(Wifi, w, h, Ruler);

        // The button fills a card too small for the name, else the two are one object in the middle.
        Assert.Equal((new GraphBox(10, 0, 20, 20), null), (Of(40, 20).Mark!.Value, Of(40, 20).Name));
        Assert.Equal((new GraphBox(7, 0, 20, 20), "Wi-Fi", 31.0), (Of(80, 20).Mark!.Value, Of(80, 20).Name!.Text, Of(80, 20).Name!.Box.X));

        // The small card: centred, 4 between.
        Assert.Equal((new GraphBox(16, 6, 28, 28), new GraphBox(0, 38, 60, 16), true), (Of(60, 60).Mark!.Value, Of(60, 60).Name!.Box, Of(60, 60).Name!.Centred));

        // A column: the button no wider than the card holds.
        Assert.Equal(new GraphBox(0, 30, 20, 20), Of(20, 80).Mark!.Value);

        // The tile.
        var tile = Of(110, 100);
        Assert.Equal((new GraphBox(12, 12, 32, 32), PressStep.Caption, new GraphBox(12, 52, 86, 16)), (tile.Mark!.Value, tile.Name!.Step, tile.Name.Box));
        Assert.Equal(("Connected", new GraphBox(12, 68, 86, 16)), (tile.Fact!.Text, tile.Fact.Box));

        // One line: the short fact at the right inset.
        var line = Of(300, 30);
        Assert.Equal((new GraphBox(12, 5, 20, 20), PressStep.Body, 40.0), (line.Mark!.Value, line.Name!.Step, line.Name.Box.X));
        Assert.Equal(("Connected", 288.0), (line.Fact!.Text, line.Fact.Box.X + line.Fact.Box.Width));

        // The 60 high line with the long fact, kept in place at the top of every larger card.
        var wide = Of(300, 60);
        Assert.Equal((new GraphBox(12, 14, 32, 32), new GraphBox(52, 12, 236, 20), "Connected, 1.2 Gbps"), (wide.Mark!.Value, wide.Name!.Box, wide.Fact!.Text));
        Assert.Equal((wide.Mark, wide.Name, wide.Fact), (Of(300, 400).Mark, Of(300, 400).Name, Of(300, 400).Fact));
    }

    [Fact]
    public void S21052_rows_stand_whole_under_the_line_or_in_the_right_half_and_say_the_link_only_where_the_line_does_not()
    {
        PressPlan Of(double w, double h) => PressLayout.Of(Wifi, w, h, Ruler);

        Assert.Empty(Of(300, 90).RowsShown);
        Assert.Equal(["Download"], Of(300, 100).RowsShown.Select(r => r.Name));
        Assert.Equal(["Download", "Upload"], Of(300, 130).RowsShown.Select(r => r.Name));
        Assert.Equal(new GraphBox(0, 60, 300, 60), Of(300, 130).Rows!.Value);
        Assert.Equal(new GraphBox(300, 7, 300, 60), Of(600, 100).Rows!.Value);

        // Too narrow for the long fact: "Connected", and the link a row of its own.
        var narrow = Of(170, 400);
        Assert.Equal("Connected", narrow.Fact!.Text);
        Assert.Equal(["Link speed", "Download", "Upload"], narrow.RowsShown.Select(r => r.Name));
    }

    [Fact]
    public void S21055_the_forms_of_a_switch()
    {
        PressPlan Of(double w, double h, bool able = true, bool refused = false) => SwitchLayout.Of(Wifi, able, refused, w, h, Ruler);

        // Too small for it: the round button.
        Assert.Null(Of(40, 40).Switch);
        Assert.Null(Of(80, 20).Switch);
        Assert.Null(Of(80, 80, refused: true).Switch);

        Assert.Equal((new GraphBox(10, 9, 40, 20), new GraphBox(0, 35, 60, 16)), (Of(60, 60).Switch!.Value, Of(60, 60).Name!.Box));
        Assert.Equal((new GraphBox(248, 5, 40, 20), 12.0, 236.0), (Of(300, 30).Switch!.Value, Of(300, 30).Name!.Box.X, Of(300, 30).Fact!.Box.X + Of(300, 30).Fact!.Box.Width));
        // The tile: the switch follows its words at the gap, and the bare room is at the foot.
        Assert.Equal((new GraphBox(12, 56, 40, 20), 12.0, 28.0), (Of(110, 100).Switch!.Value, Of(110, 100).Name!.Box.Y, Of(110, 100).Fact!.Box.Y));
        Assert.Equal(new GraphBox(248, 20, 40, 20), Of(300, 200).Switch!.Value);

        // Refused, the warning sign 12 before the switch; not available, no switch at all.
        Assert.Equal(new GraphBox(220, 22, 16, 16), Of(300, 60, refused: true).Warning!.Value);
        Assert.Null(Of(300, 60, able: false).Switch);
        Assert.Null(Of(300, 60).Mark);

        // Without a switch and with no room for the reason, its glyph stands over the name.
        var none = SwitchLayout.Of(QuickToggleFacts.Card(Locale.En, QuickToggle.RotationLock, ToggleReading.Of(false), ToggleLook.Unavailable, false, ToggleFeeds.None, Now), false, false, 100, 60, Ruler);
        Assert.Equal((null, "Rotation", 12.0, 12.0), (none.Fact, none.Name!.Text, none.Name.Box.X, none.Mark!.Value.X));
        Assert.True(none.Mark!.Value.Y + none.Mark.Value.Height <= none.Name.Box.Y);
    }

    private static PressCard Button(PowerAction action, PowerLook look = PowerLook.Rest) => PowerButtonFacts.Card(Locale.En, action, look, PowerOutcome.Error(5), Power);

    private static PressPlan Toggle(QuickToggle toggle, double w, double h, bool bare = false)
        => PressLayout.Of(QuickToggleFacts.Card(Locale.En, toggle, ToggleReading.Of(true), ToggleLook.On, false, Feeds, Now), w, h, Ruler with { Bare = bare });

    [Fact]
    public void S21067_the_box_alone_says_where_a_toggles_button_stands()
    {
        foreach (var (w, h) in from w in Sides from h in Sides select (w, h))
        {
            foreach (var bare in new[] { false, true })
            {
                var stand = QuickToggleRules.All.Select(t => Toggle(t, w, h, bare).Mark).Distinct().ToList();
                Assert.True(stand.Count == 1, $"{w}x{h}: {string.Join(", ", stand)}");
            }

            if (w is >= 60 and < 100 && h >= 60)
            {
                Assert.Single(QuickToggleRules.All.Select(t => SwitchLayout.Of(QuickToggleFacts.Card(Locale.En, t, ToggleReading.Of(true), ToggleLook.On, false, Feeds, Now), true, false, w, h, Ruler).Switch).Distinct());
            }
        }
    }

    /// <summary>[S-21068] A toggle with a short name and one with a long one, and all the others, in the same box: a label or none, its size, its button's place.</summary>
    [Fact]
    public void S21068_the_box_alone_says_whether_a_toggle_has_a_label_and_how_large()
    {
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            PressCard Card(QuickToggle toggle) => QuickToggleFacts.Card(locale, toggle, ToggleReading.Of(true), ToggleLook.On, false, ToggleFeeds.None, Now);
            var cards = QuickToggleRules.All.Select(Card).ToList();
            foreach (var bare in new[] { false, true })
            {
                var m = Ruler with { Bare = bare };
                for (var w = 20; w <= 400; w += 10)
                {
                    for (var h = 20; h <= 400; h += 10)
                    {
                        var round = cards.Select(c => PressLayout.Of(c, w, h, m)).Select(p => (p.Name?.Step, p.Mark, p.Name?.Box.X)).Distinct().ToList();
                        Assert.True(round.Count == 1, $"{locale} round {w}x{h}: {string.Join("; ", round)}");
                        var switches = cards.Select(c => SwitchLayout.Of(c, true, false, w, h, m)).Select(p => (p.Name?.Step, p.Mark, p.Switch is null, p.Name?.Box.X)).Distinct().ToList();
                        Assert.True(switches.Count == 1, $"{locale} switch {w}x{h}: {string.Join("; ", switches)}");

                        // Without a label the button is in the middle.
                        if (round[0] is { Step: null, Mark: { } mark })
                        {
                            Assert.Equal((Math.Floor((w - mark.Width) / 2), Math.Floor((h - mark.Height) / 2)), (mark.X, mark.Y));
                        }
                    }
                }
            }
        }
    }

    /// <summary>[S-21047] German's short names are no longer than English's longest: a label wherever English has one, in the same size.</summary>
    [Fact]
    public void S21047_german_has_a_label_wherever_english_has_one()
    {
        PressCard Card(Locale locale) => QuickToggleFacts.Card(locale, QuickToggle.EnergySaver, ToggleReading.Of(true), ToggleLook.On, false, ToggleFeeds.None, Now);
        var (english, german) = (Card(Locale.En), Card(Locale.De));
        for (var w = 20; w < 160; w += 10)
        {
            for (var h = 20; h <= 200; h += 10)
            {
                foreach (var of in new Func<PressCard, PressPlan>[] { c => PressLayout.Of(c, w, h, Ruler), c => SwitchLayout.Of(c, true, false, w, h, Ruler) })
                {
                    Assert.Equal((w, h, of(english).Name?.Step), (w, h, of(german).Name?.Step));
                }
            }
        }

        Assert.Equal("Sparen", PressLayout.Of(german, 60, 60, Ruler).Name!.Text);
        Assert.Equal("Energiesparmodus", PressLayout.Of(german, 300, 60, Ruler).Name!.Text);
    }

    [Fact]
    public void S21067_a_glyph_is_the_icons_size_and_smaller_only_in_a_mark_under_its_own()
    {
        Assert.Equal((16, 16, 8), (PressLayout.Glyph(new(0, 0, 32, 32), true), PressLayout.Glyph(new(0, 0, 20, 20), true), PressLayout.Glyph(new(0, 0, 10, 10), true)));
        Assert.Equal((16, 16, 8), (PressLayout.Glyph(new(0, 0, 20, 16), false), PressLayout.Glyph(new(0, 0, 16, 16), false), PressLayout.Glyph(new(0, 0, 20, 8), false)));
    }

    [Fact]
    public void S21068_at_50_every_toggle_has_its_label_in_the_least_form_and_there_is_nothing_between_it_and_caption()
    {
        var said = QuickToggleRules.All.ToDictionary(t => t, t => Toggle(t, 50, 50).Name!);
        Assert.All(said.Values, n => Assert.Equal(PressStep.Least, n.Step));
        Assert.All([("Wi-Fi", QuickToggle.Wifi), ("Bluetooth", QuickToggle.Bluetooth), ("Quiet", QuickToggle.DoNotDisturb), ("Airplane", QuickToggle.AirplaneMode), ("Rotation", QuickToggle.RotationLock)], t => Assert.Equal(t.Item1, said[t.Item2].Text));
        Assert.Equal((9.0, 12.0), (PressMeasures.StepOf(PressStep.Least).FontSize, PressMeasures.StepOf(PressStep.Caption).FontSize));
        Assert.Equal(PressStep.Caption, Toggle(QuickToggle.Wifi, 70, 70).Name!.Step);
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

        // Rows with one way to say each value stand in halves from 600 on.
        Assert.Equal(300, PressLayout.Of(Wifi, 600, 100, Ruler).Rows!.Value.X);
    }

    [Fact]
    public void S21067_under_100_wide_one_object_in_the_middle_and_from_there_on_everything_at_the_left_inset()
    {
        foreach (var (name, _, of) in Plans())
        {
            var inset = name.StartsWith("transparent", StringComparison.Ordinal) || name.StartsWith("switch transparent", StringComparison.Ordinal) ? 0 : FamilySpace.Inset;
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
    public void S21055_a_strip_keeps_its_switch_where_the_name_and_the_switch_fit()
    {
        var strip = SwitchLayout.Of(Wifi, true, false, 200, 20, Ruler);
        Assert.Equal((new GraphBox(148, 0, 40, 20), "Wi-Fi", null), (strip.Switch!.Value, strip.Name!.Text, strip.Fact));
        Assert.NotNull(SwitchLayout.Of(Wifi, true, false, 240, 24, Ruler).Switch);

        // No switch and no room for the reason: the round form says which one it is.
        Assert.NotNull(SwitchLayout.Of(Wifi, able: false, refused: false, 200, 20, Ruler).Mark);
    }

    [Fact]
    public void S21061_a_power_buttons_glyph_stands_bare_and_a_low_card_says_its_name()
    {
        PressPlan Of(PowerAction action, double w, double h) => PressLayout.Of(Button(action), w, h, Ruler);

        Assert.Equal((null, "Lock"), (Of(PowerAction.Lock, 40, 20).Mark, Of(PowerAction.Lock, 40, 20).Name!.Text));
        Assert.Equal((new GraphBox(0, 0, 40, 20), null), (Of(PowerAction.Hibernate, 40, 20).Mark!.Value, Of(PowerAction.Hibernate, 40, 20).Name));

        // Beside its name on a low card a bare glyph keeps 6, and 2 only where the name needs the room.
        foreach (var (w, h, gap) in new[] { (100.0, 30.0, 6.0), (100, 20, 6), (80, 20, 2) })
        {
            var low = PressLayout.Of(Button(PowerAction.Shutdown, PowerLook.Failed), w, h, new PressMeasures((text, step) => text.Length * (step == PressStep.Body ? 7.4 : 5.9)));
            Assert.Equal(("Shut down", gap), (low.Name!.Text, low.Name.Box.X - low.Mark!.Value.X - low.Mark.Value.Width));
        }

        // The glyph's middle where a round button's is.
        Assert.Equal(new GraphBox(12, 20, 16, 16), Of(PowerAction.Lock, 110, 100).Mark!.Value);
        Assert.Equal((new GraphBox(12, 22, 16, 16), 36.0), (Of(PowerAction.Lock, 300, 60).Mark!.Value, Of(PowerAction.Lock, 300, 60).Name!.Box.X));

        // A name too long for a small card on two lines, or its short one.
        Assert.Equal(("Shut\ndown", 2), (Of(PowerAction.Shutdown, 50, 60).Name!.Text, Of(PowerAction.Shutdown, 50, 60).Name!.Lines));
        Assert.Equal("Display\noff", Of(PowerAction.ScreenOff, 60, 60).Name!.Text);
        Assert.Equal("Display", Of(PowerAction.ScreenOff, 50, 50).Name!.Text);
        Assert.Equal("Display off", Of(PowerAction.ScreenOff, 110, 100).Name!.Text);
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
        Assert.Equal(("Click again", "Click again to shut down"), (Of(130, 30).Name!.Text, Of(180, 30).Name!.Text));
        Assert.Equal("Again?", Of(60, 60).Name!.Text);

        Assert.Equal(new GraphBox(12, 52, 276, 2), Of(300, 60).Run!.Value);
        Assert.Equal(new GraphBox(12, 26, 276, 2), Of(300, 30).Run!.Value);

        // A low card: under the glyph, which moves up for it; none under a word.
        Assert.Equal((new GraphBox(6, 18, 8, 2), 17.0), (Of(20, 20).Run!.Value, Of(20, 20).Mark!.Value.Height));
        Assert.Null(Of(80, 20).Run);
        Assert.Null(PressLayout.Of(Button(PowerAction.Shutdown), 300, 60, Ruler).Run);
    }
}
