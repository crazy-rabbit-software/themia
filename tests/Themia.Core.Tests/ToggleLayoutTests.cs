using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-22800]..[S-22807] Where everything on a quick toggle's card stands in its four styles, walked over every size a card can have: the box alone
/// decides, never the name or the state; everything on a whole DIP inside the card; the lamp to one margin all round.
/// </summary>
public sealed class ToggleLayoutTests
{
    /// <summary>About Segoe UI's widths, a shade wide.</summary>
    private static readonly ToggleMeasures Ruler = new((text, step) => Math.Ceiling(text.Length * MeterSteps.Of(step).FontSize * (MeterSteps.Of(step).SemiBold ? 0.5 : 0.48)));

    private static IEnumerable<double> Sides => [20, 22, 24, 28, .. Enumerable.Range(3, 38).Select(i => 10.0 * i), 600, 800];

    private static IEnumerable<(double Width, double Height)> Boxes => from w in Sides from h in Sides select (w, h);

    private static readonly QuickToggleStyle[] Styles = Enum.GetValues<QuickToggleStyle>();

    private static ToggleCard Card(QuickToggle toggle, Locale locale = Locale.En) => QuickToggleFacts.Card(locale, toggle, ToggleReading.Of(true), ToggleLook.On, false);

    private static readonly (string Name, ToggleCard Card)[] States =
    [
        ("at rest", Card(QuickToggle.DoNotDisturb)),
        ("refused", QuickToggleFacts.Card(Locale.En, QuickToggle.DoNotDisturb, ToggleReading.Of(false), ToggleLook.Off, true)),
        ("not there", QuickToggleFacts.Card(Locale.En, QuickToggle.RotationLock, ToggleReading.Blocked(ToggleBlock.NoHardware), ToggleLook.Unavailable, false)),
    ];

    private static TogglePlan Of(QuickToggleStyle style, double w, double h, QuickToggle toggle = QuickToggle.Wifi, bool on = true) => ToggleLayout.Of(Card(toggle), style, on, w, h, Ruler);

    [Fact]
    public void S22800_everything_stands_on_a_whole_dip_inside_the_card_and_every_word_has_its_room()
    {
        var wrong = new List<string>();
        foreach (var style in Styles)
        {
            foreach (var (state, card) in States)
            {
                foreach (var bare in new[] { false, true })
                {
                    foreach (var on in new[] { false, true })
                    {
                        foreach (var (w, h) in Boxes)
                        {
                            var plan = ToggleLayout.Of(card, style, on, w, h, Ruler with { Bare = bare });
                            foreach (var box in new[] { plan.Lamp, plan.Knob, plan.Glyph, plan.Line, plan.Name?.Box, plan.Trouble?.Box }.OfType<GraphBox>())
                            {
                                if (box.X < 0 || box.Y < 0 || box.Width <= 0 || box.Height <= 0 || box.X + box.Width > w || box.Y + box.Height > h || box.X % 1 != 0 || box.Y % 1 != 0)
                                {
                                    wrong.Add($"{style} {state} {w}x{h} bare {bare}: {box}");
                                }
                            }

                            foreach (var text in new[] { plan.Name, plan.Trouble }.OfType<ToggleText>())
                            {
                                if (text.Text.Split('\n').Any(l => Ruler.Width(l, text.Step) > text.Box.Width))
                                {
                                    wrong.Add($"{style} {state} {w}x{h} bare {bare}: \"{text.Text}\" has no room");
                                }
                            }

                            // The words, the glyph and the bar lie off each other.
                            GraphBox?[] parts = [plan.Name?.Box, plan.Trouble?.Box, plan.Glyph, style == QuickToggleStyle.Bar ? plan.Lamp : null];
                            var placed = parts.OfType<GraphBox>().ToList();
                            for (var i = 0; i < placed.Count; i++)
                            {
                                for (var j = i + 1; j < placed.Count; j++)
                                {
                                    var (a, b) = (placed[i], placed[j]);
                                    if (a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height)
                                    {
                                        wrong.Add($"{style} {state} {w}x{h} bare {bare}: {a} on {b}");
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}\n" + string.Join('\n', wrong.Take(25)));
    }

    [Fact]
    public void S21068_the_box_alone_says_the_form_the_size_of_the_name_and_where_the_lamp_stands()
    {
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            var cards = QuickToggleRules.All.Select(t => Card(t, locale)).ToList();
            foreach (var style in Styles)
            {
                foreach (var (w, h) in Boxes)
                {
                    var looks = cards.Select(c => ToggleLayout.Of(c, style, true, w, h, Ruler)).Select(p => (p.Name?.Step, p.Lamp, p.Knob, p.Line, p.Glyph?.Width, p.Glyph?.Y)).Distinct().ToList();
                    Assert.True(looks.Count == 1, $"{locale} {style} {w}x{h}: {string.Join("; ", looks)}");
                }
            }
        }
    }

    [Fact]
    public void S22800_the_state_moves_nothing_but_a_switchs_knob()
    {
        foreach (var style in Styles)
        {
            foreach (var (w, h) in Boxes)
            {
                var (on, off) = (Of(style, w, h, on: true), Of(style, w, h, on: false));
                Assert.Equal(on with { Knob = null, Glyph = null }, off with { Knob = null, Glyph = null });
                Assert.Equal((style, w, h, on.Knob is null), (style, w, h, on.Glyph == off.Glyph));
            }
        }
    }

    [Fact]
    public void S22800_a_larger_card_never_loses_the_name()
    {
        foreach (var style in Styles)
        {
            foreach (var toggle in new[] { QuickToggle.Wifi, QuickToggle.DoNotDisturb })
            {
                BoxWalk.Contain($"{style} {toggle}", (w, h) => Of(style, w, h, toggle).Name is not { } name ? []
                    : name.Text == Card(toggle).Names.Ways[0].Text ? ["a name", "the whole name"] : ["a name"]);
            }
        }
    }

    [Fact]
    public void S22805_the_lamp_keeps_one_margin_all_round()
    {
        Assert.Equal([2.0, 4, 4, 8, 8, 12, 12], new[] { 20.0, 30, 40, 60, 90, 100, 300 }.Select(s => ToggleLayout.Margin(s, s)));
        foreach (var style in new[] { QuickToggleStyle.Button, QuickToggleStyle.Switch, QuickToggleStyle.Bar })
        {
            foreach (var (w, h) in Boxes.Where(b => b is { Width: >= 100, Height: >= 100 } or { Width: < 100 }))
            {
                var (lamp, margin) = (Of(style, w, h).Lamp!.Value, ToggleLayout.Margin(w, h));
                Assert.Equal((style, w, h, margin, w - margin, h - margin), (style, w, h, lamp.X, lamp.X + lamp.Width, lamp.Y + lamp.Height));
            }
        }

        // The whole card is the lamp; on a transparent card every lamp reaches the edges.
        Assert.Equal(new GraphBox(0, 0, 110, 100), Of(QuickToggleStyle.Filled, 110, 100).Lamp!.Value);
        Assert.Equal(new GraphBox(0, 0, 60, 60), ToggleLayout.Of(Card(QuickToggle.Wifi), QuickToggleStyle.Button, true, 60, 60, Ruler with { Bare = true }).Lamp!.Value);
    }

    [Fact]
    public void S22801_a_filled_card_has_glyph_and_name_in_its_middle_beside_each_other_on_a_low_one()
    {
        var tile = Of(QuickToggleStyle.Filled, 110, 100);
        Assert.True(tile is { Whole: true, OnLamp: true, Knob: null, Line: null, Name.Centred: true });
        Assert.Equal((47.0, 16.0), (tile.Glyph!.Value.X, tile.Glyph.Value.Width));
        Assert.True(tile.Name!.Box.Y > tile.Glyph.Value.Y + 16);

        var low = Of(QuickToggleStyle.Filled, 170, 60);
        Assert.True(low.Name!.Box.X > low.Glyph!.Value.X + 16);
        Assert.Null(Of(QuickToggleStyle.Filled, 30, 30).Name);
    }

    [Fact]
    public void S22802_the_title_bar_and_the_button_under_it_then_beside_the_name_then_alone()
    {
        var card = Of(QuickToggleStyle.Button, 110, 100);
        Assert.Equal((new GraphBox(12, 42, 86, 46), new GraphBox(12, 29, 86, 1), 12.0, MeterStep.CaptionStrong), (card.Lamp!.Value, card.Line!.Value, card.Name!.Box.X, card.Name.Step));
        Assert.Equal(MeterStep.BodyStrong, Of(QuickToggleStyle.Button, 230, 100).Name!.Step);

        Assert.Equal((new GraphBox(178, 4, 44, 22), null, 12.0), (Of(QuickToggleStyle.Button, 230, 30).Lamp!.Value, Of(QuickToggleStyle.Button, 230, 30).Line, Of(QuickToggleStyle.Button, 230, 30).Name!.Box.X));
        Assert.Equal(new GraphBox(107, 8, 55, 44), Of(QuickToggleStyle.Button, 170, 60).Lamp!.Value);
        Assert.Equal((new GraphBox(8, 8, 44, 44), null), (Of(QuickToggleStyle.Button, 60, 60).Lamp!.Value, Of(QuickToggleStyle.Button, 60, 60).Name));
    }

    [Fact]
    public void S22803_a_switchs_knob_is_half_its_track_at_the_right_while_on_and_at_the_top_on_a_tall_one()
    {
        var (on, off) = (Of(QuickToggleStyle.Switch, 110, 100), Of(QuickToggleStyle.Switch, 110, 100, on: false));
        Assert.Equal((new GraphBox(55, 44, 41, 42), new GraphBox(14, 44, 41, 42)), (on.Knob!.Value, off.Knob!.Value));
        Assert.True(Of(QuickToggleStyle.Switch, 60, 160).Knob!.Value.Y < Of(QuickToggleStyle.Switch, 60, 160, on: false).Knob!.Value.Y);

        // Too short to have two ends: a button.
        Assert.Null(Of(QuickToggleStyle.Switch, 30, 30).Knob);
    }

    [Fact]
    public void S22804_the_light_bar_lies_along_the_foot_and_at_a_strips_end()
    {
        Assert.Equal(new GraphBox(12, 76, 86, 12), Of(QuickToggleStyle.Bar, 110, 100).Lamp!.Value);
        Assert.Equal(new GraphBox(8, 44, 154, 8), Of(QuickToggleStyle.Bar, 170, 60).Lamp!.Value);
        Assert.Equal((new GraphBox(170, 11, 48, 8), 12.0), (Of(QuickToggleStyle.Bar, 230, 30).Lamp!.Value, Of(QuickToggleStyle.Bar, 230, 30).Glyph!.Value.X));
    }

    [Fact]
    public void S22805_the_glyph_is_16_and_32_only_on_a_large_card()
    {
        foreach (var style in Styles)
        {
            Assert.Equal((style, 16.0, 32.0), (style, Of(style, 110, 100).Glyph!.Value.Width, Of(style, 300, 200).Glyph!.Value.Width));
            Assert.All(Boxes, b => Assert.True(Of(style, b.Width, b.Height).Glyph!.Value.Width >= 10, $"{style} {b}"));
        }
    }

    [Fact]
    public void S22806_why_it_cannot_be_switched_is_said_where_the_card_has_room()
    {
        foreach (var (name, card) in States.Skip(1))
        {
            foreach (var style in Styles)
            {
                foreach (var (w, h) in new[] { (110.0, 100.0), (230, 100), (300, 200) })
                {
                    Assert.True(ToggleLayout.Of(card, style, false, w, h, Ruler).Trouble is not null, $"{name} {style} {w}x{h}");
                }
            }

            // On a strip it stands in the lamp's place.
            foreach (var style in new[] { QuickToggleStyle.Button, QuickToggleStyle.Switch, QuickToggleStyle.Bar })
            {
                Assert.True(ToggleLayout.Of(card, style, false, 300, 30, Ruler) is { Trouble.AtEnd: true, Lamp: null, Name: not null }, $"{name} {style}");
            }
        }

        // One that can be switched says nothing but its name.
        Assert.All(Styles, s => Assert.Null(Of(s, 300, 200).Trouble));
    }

    [Fact]
    public void S22807_the_facts_stand_under_the_pointer()
    {
        var now = new DateTimeOffset(2026, 10, 14, 9, 30, 0, TimeSpan.FromHours(2));
        string Hover(QuickToggle toggle, bool on, ToggleDetail? detail = null, ToggleFeeds? feeds = null, bool refused = false)
            => QuickToggleFacts.Hover(Locale.En, toggle, ToggleReading.Of(on, detail), on ? ToggleLook.On : ToggleLook.Off, refused, feeds ?? ToggleFeeds.None, now);

        var mouse = new BluetoothSnapshot(BluetoothStatus.Ok, [new("Mouse", "m", true, BluetoothDeviceKind.Mouse, 64), new("Slim Pen 2", "p", true, BluetoothDeviceKind.Pen, 18)]);
        Assert.Equal("Bluetooth: On\n2 connected\nSlim Pen 2: 18%\nMouse: 64%", Hover(QuickToggle.Bluetooth, true, feeds: new ToggleFeeds(Bluetooth: mouse)));
        Assert.Equal("Sound: On\nSpeakers at 62%", Hover(QuickToggle.Sound, true, new() { Level = 0.62, Device = "Speakers" }));
        Assert.Equal("Night light: Off", Hover(QuickToggle.NightLight, false));
        Assert.Equal("Bluetooth: Windows did not switch it", Hover(QuickToggle.Bluetooth, true, feeds: new ToggleFeeds(Bluetooth: mouse), refused: true));
    }
}
