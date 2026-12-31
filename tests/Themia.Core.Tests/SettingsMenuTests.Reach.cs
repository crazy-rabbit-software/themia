using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Motion;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-20350] WR-136 on the Appearance page: a line is offered only while something drawn reads it. What is drawn is
/// <see cref="Drawn"/>, made of the rules the card, the items and the text draw by, never of the page's own.
/// </summary>
public sealed partial class SettingsMenuTests
{
    /// <summary>A host with no widget, so the app-wide look alone is worn; its design as <paramref name="shape"/> leaves it.</summary>
    private static FakeHost Dressed(Action<DesignState> shape)
    {
        var host = new FakeHost();
        host.State.Views.Clear();
        shape(host.State.Design);
        return host;
    }

    /// <summary>
    /// Everything a widget under the app-wide look draws of the design, over a wallpaper: its card (the fill, the frost, the
    /// border or the glass, the grain), its items and its text, in every theme it can be in.
    /// </summary>
    private static string Drawn(DesignState design)
    {
        var tokens = design.Tokens;
        var said = new List<object?> { design.Theme, design.AccentColours, tokens.Rendering, design.CornerRadiusPx, design.FontFamily, design.FontScale, tokens.Type(), design.ItemTextColours };
        foreach (var dark in design.Theme switch { AppTheme.Dark => [true], AppTheme.Light => [false], _ => new[] { true, false } })
        {
            var card = DesignLook.Card(design.Background, dark, design.BlurBehind);
            var accent = DesignLook.Accent(design, dark) ?? new RgbColor(0, 0x78, 0xD4);
            said.Add(card);
            if (DesignLook.Frosts(card, design.BlurBehind, picture: true, ownImage: false, design.Material == CardMaterial.LiquidGlass))
            {
                said.Add(LookRules.Frost(tokens));
            }

            if (card.Painted)
            {
                said.Add(tokens.Grain);
            }

            var glass = design.Material == CardMaterial.LiquidGlass;
            if (glass && LiquidGlass.Wears(card))
            {
                var look = LiquidGlass.For(dark, tokens, accent);
                said.AddRange([.. look.Glow, .. look.LensBands, look.DividerAlpha, look.RimWidth]);
                said.AddRange(look.RimWidth > 0 ? [.. look.Rim] : []);
                if (card.Kind == FillKind.Default)
                {
                    said.Add(look.Tint);
                    foreach (var behind in design.BlurBehind ? [0, 0.1, 0.25, 0.5, 0.75, 1] : new double?[] { null })
                    {
                        said.Add(LiquidGlass.TintOpacity(look, dark, behind, LookRules.Label(ItemTextTier.Primary, dark, tokens), LookRules.Label(ItemTextTier.Secondary, dark, tokens)));
                    }
                }

                var rings = design.BlurBehind ? LiquidGlass.LiftRings(look).Where(ring => ring.Alpha > 0).ToList() : [];
                said.AddRange(rings.Cast<object?>());
                said.Add(rings.Count > 0 ? look.ShadowOffsetY : null);
            }
            else
            {
                var border = DesignLook.Border(card, design.BorderStyle, design.BorderWidthPx, design.BorderOpacity);
                said.AddRange(border.Visible ? [border.Thickness, border.Opacity, border.RoundCaps, .. border.Dashes, design.BorderColours] : []);
            }

            if (!glass && card is { Kind: FillKind.Default, Painted: true })
            {
                said.Add(LookRules.AccentShare(tokens));
            }

            said.AddRange(Enum.GetValues<ItemTextTier>().Select(t => (object?)LookRules.Label(t, dark, tokens)));
            foreach (var role in Enum.GetValues<ItemRole>())
            {
                foreach (var state in Enum.GetValues<ItemState>())
                {
                    said.Add(ItemLook.Ink(role, state, design.ItemBackground, dark, tokens));
                }
            }

            // The family's own track (a ring's, a row's divider), whatever the items lie on.
            said.Add(tokens.InnerSurface == InnerSurface.Vibrant ? LookRules.Inner(ItemRole.Track, ItemState.Rest, tokens) : null);
        }

        // [S-20496] The dividers of the lists a widget under this look draws, by the rule that draws them.
        var ground = WidgetGrounds.Of(design.Background, new FillChoice(), null);
        said.Add(RowDividers.Between(ItemStyle.List, ground) ? RowDividers.Ends(tokens.RowDividers, RowDividers.TextStart(16)) : null);
        return string.Join('\n', said);
    }

    /// <summary>The settings that decide others, in every combination that can matter to one line: the card's, then the items' and the text's.</summary>
    private static IEnumerable<(string Name, Action<DesignState> Shape)> DecidingStates()
    {
        (string, FillChoice)[] fills =
        [
            ("theme colour", FillChoice.Default()), ("opaque", FillChoice.Of("#204060", 1)), ("half", FillChoice.Of("#204060", 0.5)),
            ("clear", FillChoice.Of("#204060", 0)), ("transparent", FillChoice.Transparent()),
        ];
        foreach (var (name, fill) in fills)
        {
            foreach (var theme in Enum.GetValues<AppTheme>())
            {
                foreach (var blur in new[] { true, false })
                {
                    foreach (var border in new[] { WidgetBorderStyle.None, WidgetBorderStyle.Solid })
                    {
                        foreach (var width in new[] { 0, 2 })
                        {
                            yield return ($"solid, {name}, {theme}, blur {blur}, border {border} {width}", d =>
                            {
                                (d.Material, d.Background, d.Theme, d.BlurBehind) = (CardMaterial.Solid, fill.Clone(), theme, blur);
                                (d.BorderStyle, d.BorderWidthPx) = (border, width);
                            });
                        }
                    }

                    foreach (var (rim, lift) in new[] { (1, 1), (0, 1), (1, 0) })
                    {
                        yield return ($"glass, {name}, {theme}, blur {blur}, rim {rim}, lift {lift}", d =>
                        {
                            (d.Material, d.Background, d.Theme, d.BlurBehind) = (CardMaterial.LiquidGlass, fill.Clone(), theme, blur);
                            (d.Tokens.RimWidth, d.Tokens.ShadowStrength) = (rim, lift);
                        });
                    }
                }
            }
        }

        foreach (var (name, fill) in fills)
        {
            foreach (var surface in Enum.GetValues<InnerSurface>())
            {
                foreach (var vibrancy in new[] { 0, 1 })
                {
                    yield return ($"items {name}, {surface}, vibrancy {vibrancy}", d =>
                    {
                        d.ItemBackground = fill.Clone();
                        (d.Tokens.InnerSurface, d.Tokens.Vibrancy) = (surface, vibrancy);
                    });
                }
            }
        }
    }

    /// <summary>What a line can be set to; none for a line that sets nothing.</summary>
    private static IEnumerable<Action> Tries(SettingsLine line) => line switch
    {
        SettingsSlider s => new[] { s.Min, s.Max, (s.Min + s.Max) / 2 }.Select(v => (Action)(() => s.Set(v))),
        SettingsToggle t => [() => t.Set(!t.On)],
        SettingsChoice c => c.Options.Where(o => !o.Holds && !o.Disabled).Select(o => o.Pick),
        SettingsColour c => [() => c.Set("#13579B")],
        SettingsFill f => [() => f.Set(FillChoice.Of("#13579B", 0.4)), () => f.Set(FillChoice.Transparent())],
        SettingsFont f => [() => f.Set("Georgia")],
        _ => [],
    };

    [Fact]
    public void S20350_no_line_of_the_appearance_page_is_offered_that_the_look_does_not_read()
    {
        var wrong = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var (name, shape) in DecidingStates())
        {
            var host = Dressed(shape);
            string Offered() => string.Join('|', AppearanceLines(host).Where(l => !l.Disabled).Select(l => l.Key));
            var before = Drawn(host.State.Design);
            var offeredBefore = Offered();

            // Whether any value of it shows: in what is drawn, or (for one that decides others) in what it brings or takes.
            bool Reaches(IEnumerable<Action> tries)
            {
                var reaches = false;
                foreach (var set in tries)
                {
                    set();
                    reaches |= Drawn(host.State.Design) != before || Offered() != offeredBefore;
                    host.State.Design = new DesignState();
                    shape(host.State.Design);
                }

                return reaches;
            }

            // Style writes every field, and asks first ([S-6483]), and a motion shows in time: left out.
            // A greyed card's own lines are not reached: they count as greyed with it.
            static IEnumerable<(SettingsLine Line, bool Live)> Walk(IEnumerable<SettingsLine> lines, bool live) => lines.SelectMany(l => l is SettingsSubmenu s
                ? Walk(s.Lines, live && !l.Disabled)
                : [(l, live && !l.Disabled)]);
            var all = Walk(SettingsMenu.Appearance(host).Lines, true).ToList();
            foreach (var (line, _) in all.Where(l => l.Live && l.Line.Key != "appearance/style" && !l.Line.Key.StartsWith(SettingsMenu.Keys.Motion, StringComparison.Ordinal) && Tries(l.Line).Any()))
            {
                if (!Reaches(Tries(line)))
                {
                    wrong.Add($"{line.Key} is offered and reaches nothing ({name})");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}:\n" + string.Join("\n", wrong.Take(40)));
    }

    [Fact]
    public void S20350_what_decides_a_line_on_the_page_hides_it_or_greys_it_saying_why()
    {
        string[] Keys(FakeHost host) => [.. AppearanceLines(host).Select(l => l.Key)];
        string? Why(FakeHost host, string key)
        {
            var line = Assert.Single(AppearanceLines(host), l => l.Key == key);
            Assert.Equal(line.Disabled, line.Why is not null);
            return line.Why;
        }

        // Hidden: the choice that decides stands above it.
        const string more = "appearance/more/";
        string[] border = [more + "borderWidth", more + "borderColour", more + "borderOpacity"];
        Assert.Subset(Keys(Dressed(d => d.BorderStyle = WidgetBorderStyle.Solid)).ToHashSet(), border.ToHashSet());
        Assert.Empty(Keys(Dressed(d => d.BorderStyle = WidgetBorderStyle.None)).Intersect(border));
        Assert.Empty(Keys(Dressed(d => (d.Material, d.BorderStyle) = (CardMaterial.LiquidGlass, WidgetBorderStyle.Solid))).Intersect(border.Append(more + "border")));
        Assert.DoesNotContain(more + "trackOpacity", Keys(new FakeHost()));
        Assert.Contains(more + "trackOpacity", Keys(EveryToken()));

        // Greyed: a slider decides, so nothing jumps under the pointer, or a setting of another group.
        Assert.Equal("Border width is at 0", Why(Dressed(d => (d.BorderStyle, d.BorderWidthPx) = (WidgetBorderStyle.Solid, 0)), more + "borderColour"));
        var opaque = Dressed(d => (d.Material, d.Background) = (CardMaterial.Solid, FillChoice.Of("#204060", 1)));
        Assert.Equal(Str.SettingsPages_Look_WhyOpacity.Text(), Why(opaque, more + "blur"));
        Assert.Equal("Needs Card colour set to Theme colour", Why(opaque, more + "accentTint"));
    }

    [Fact]
    public void S20353_a_moment_of_no_style_has_no_length_and_nothing_to_play()
    {
        var host = new FakeHost();
        host.State.Design.UnlockAnimation = IntroAnimation.None;
        Assert.All(At<SettingsSubmenu>(host, "motion", "motion/unlock").Lines, l => Assert.IsType<SettingsChoice>(l));
        host.State.Design.UnlockAnimation = IntroAnimation.Fade;
        Assert.Contains(At<SettingsSubmenu>(host, "motion", "motion/unlock").Lines, l => l is SettingsCommand);
        Assert.Contains(At<SettingsSubmenu>(host, "motion", "motion/unlock").Lines, l => l is SettingsSlider);
    }

    [Fact]
    public void S20354_remove_image_is_there_only_while_a_selected_widget_has_one()
    {
        static string[] Lines(string? image) => [.. SelectionPage.Image(QuickSetOffer.None with { BackgroundImage = image }, () => { }, () => { }).Tools.Select(t => t.Key)];
        Assert.Equal(["image/choose"], Lines(string.Empty));
        Assert.Equal(["image/choose", "image/remove"], Lines(@"C:\pictures\a.png"));

        // Several that differ: one of them has a picture.
        Assert.Equal(["image/choose", "image/remove"], Lines(null));
        Assert.Equal(Str.Groups_Page_Mixed.Text(), SelectionPage.Image(QuickSetOffer.None with { BackgroundImage = null }, () => { }, () => { }).Value);
    }

    [Fact]
    public void S20354_background_and_alignment_say_what_holds_or_mixed_and_pick_only_another()
    {
        var picked = new List<WidgetGround>();
        var card = SelectionPage.Ground(QuickSetOffer.None with { Ground = WidgetGround.Card }, picked.Add);
        Assert.Equal("Card", card.Value);
        foreach (var option in card.Options)
        {
            option.Pick();
        }

        Assert.Equal([WidgetGround.Transparent], picked);
        var mixed = SelectionPage.Align(QuickSetOffer.None with { Align = null }, _ => { });
        Assert.Equal(Str.Groups_Page_Mixed.Text(), mixed.Value);
        Assert.DoesNotContain(mixed.Options, o => o.Holds);
    }
}
