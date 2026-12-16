using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-14930]..[S-14935] The text widget's base rules: its size, its room, its words for none and what it opens.</summary>
public sealed class TextRulesTests
{
    private sealed class Text : WidgetConfig
    {
        public override WidgetConfig Clone() => new Text();
    }

    private static TextKind Kind(int lines = 1, bool lead = true)
        => new("t", "k", Glyphs.Music, LocalText.Fixed("T"), LocalText.Fixed("D"), [], () => new Text()) { Lines = lines, Lead = lead };

    // ---- [S-14930] the size -----------------------------------------------------------------------------

    [Fact]
    public void S14930_a_new_card_is_its_line_in_the_inset_160_to_420_wide()
    {
        var sizing = TextRules.Sizing(Kind());

        Assert.Equal(new SizeDip(240, 12 + 28 + 12), sizing.Natural);
        Assert.Equal(new SizeDip(420, 52), sizing.Max);
        Assert.Equal(12 + 56 + 12, TextRules.Sizing(Kind(lines: 2)).Natural.Height);
    }

    [Fact]
    public void S14930_it_scales_down_to_its_line_at_the_legibility_floor_never_under_the_least_widget()
    {
        var sizing = TextRules.Sizing(Kind());
        var least = Math.Max(WidgetSizing.LeastScaled, Math.Ceiling((TextRules.Ink(1) * ScaleFloor.Text / FamilyType.TitleSize) + 24));

        Assert.Equal(least, sizing.Min.Height);
        Assert.True(sizing.Min.Height < sizing.Natural.Height);
        Assert.True(sizing.Min.Width < TextRules.MinWidth);
    }

    [Fact]
    public void S14930_S14938_its_lines_are_one_to_six()
    {
        Assert.Equal(1, TextRules.Lines(0));
        Assert.Equal(2, TextRules.Lines(2));
        Assert.Equal(6, TextRules.MostLines);
        Assert.Equal(TextRules.MostLines, TextRules.Lines(9));
        Assert.Equal(TextRules.Sizing(Kind(lines: 6)).Natural, TextRules.Sizing(Kind(lines: 7)).Natural);
    }

    // ---- [S-14937]..[S-14939] the face's optional parts ------------------------------------------------------

    [Fact]
    public void S14937_a_kinds_face_has_no_part_of_its_own_and_sizes_as_its_line()
    {
        var face = TextFace.Of(Kind(lines: 2, lead: false));

        Assert.False(face.HasParts);
        Assert.Equal(TextRules.Sizing(Kind(lines: 2, lead: false)), TextRules.Sizing(face));
    }

    [Fact]
    public void S14937_a_line_under_is_the_steps_line_under_in_the_block_and_never_gives_way()
    {
        var face = new TextFace(2, Lead: false) { Under = true };
        var sizing = TextRules.Sizing(face);

        Assert.Equal(FamilyType.Caption, TextRules.UnderStep);
        Assert.Equal(12 + (2 * 28) + 16 + 12, sizing.Natural.Height);

        // Its least is the whole block at the scale its Caption line reaches 9 (WR-18: nothing gives way), in the inset.
        var whole = TextRules.Face(face).WholeLeastBox();
        Assert.Equal(Math.Ceiling(whole.Height + 24), sizing.Min.Height);
        Assert.Equal(9.0 / 12, whole.Width / (TextRules.NaturalWidth - 24), 6);
        Assert.Equal(StretchRoom.Face, sizing.Room);
    }

    [Fact]
    public void S14939_a_mark_stands_over_the_text_at_the_steps_size_and_holds_the_least_to_the_glyph_floor()
    {
        var face = new TextFace(1, Lead: false) { Mark = Glyphs.Quote };
        var sizing = TextRules.Sizing(face);

        Assert.Equal(20, TextRules.MarkSize);
        Assert.Equal(12 + 20 + TextRules.MarkGap + 28 + 12, sizing.Natural.Height);
        Assert.Equal(TextRules.Tall(face) + 24, sizing.Natural.Height);

        // A 20 glyph reaches its 12 floor at 0.6, before the 20 text reaches 9 at 0.45.
        Assert.Equal(0.6, TextRules.Face(face).WholeLeastBox().Width / (TextRules.NaturalWidth - 24), 6);
    }

    [Fact]
    public void S14938_a_short_text_is_set_on_one_line_as_wide_as_it_asks()
    {
        var set = TextRules.Set(new TextFace(3, Lead: false), [("Less is more.", null)]);

        Assert.Equal(1, set.Lines);
        Assert.Equal(Math.Ceiling(Math.Max(136, TextRules.Wide("Less is more.", TextRules.Step))), set.Set);
    }

    [Fact]
    public void S14938_the_widest_text_sets_the_width_and_the_lines_for_every_text_of_the_list()
    {
        const string Tree = "The best time to plant a tree was 20 years ago. The second best is now.";
        var face = new TextFace(3, Lead: false) { Under = true };
        var alone = TextRules.Set(face, [(Tree, "Chinese Proverb")]);
        var list = TextRules.Set(face, [("Less is more.", "Mies"), (Tree, "Chinese Proverb"), ("Done.", null)]);

        // The card is the same whatever the list shows (WR-15): the tree's width and lines hold the short ones too.
        Assert.Equal(alone, list);
        Assert.Equal(3, list.Lines);
        Assert.True(TextRules.Count(Tree, list.Set) <= 3);
        Assert.True(TextRules.Count(Tree, list.Set - 2) > 3);
        Assert.InRange(list.Set, 136, 396);
        Assert.Equal(list.Set + 24, TextRules.Sizing(list).Natural.Width);
    }

    [Fact]
    public void S14938_a_text_longer_than_its_lines_at_the_widest_card_is_cut_there_never_widening_it()
    {
        var text = string.Join(' ', Enumerable.Repeat("everything", 60));
        var set = TextRules.Set(new TextFace(2, Lead: false), [(text, null)]);

        Assert.Equal(TextRules.MaxWidth - 24, set.Set);
        Assert.Equal(2, set.Lines);
    }

    [Fact]
    public void S14938_no_texts_is_the_least_width_on_one_line()
    {
        var set = TextRules.Set(new TextFace(4, Lead: false), []);

        Assert.Equal((TextRules.MinWidth - 24, 1), (set.Set, set.Lines));
    }

    [Fact]
    public void S14938_a_line_under_wider_than_its_text_widens_the_set()
    {
        var set = TextRules.Set(new TextFace(2, Lead: false) { Under = true }, [("Go.", "— Somebody With A Rather Long Name Indeed")]);

        Assert.Equal(Math.Ceiling(TextRules.Wide("— Somebody With A Rather Long Name Indeed", TextRules.UnderStep)), set.Set);
        Assert.Equal(1, set.Lines);
    }

    [Fact]
    public void S14938_a_word_counts_its_lines_on_the_widest_advances()
    {
        Assert.Equal(1, TextRules.Count("a b", 1000));
        Assert.Equal(2, TextRules.Count("aaaa bbbb", TextRules.Wide("aaaa", TextRules.Step) + 1));
        Assert.Equal(int.MaxValue, TextRules.Count("aaaaaaaa", 10));
    }

    // ---- [S-14945] the press ---------------------------------------------------------------------------------

    [Theory]
    [InlineData(WidgetKey.Right, true, false, TextPress.Next)]
    [InlineData(WidgetKey.Space, true, true, TextPress.Next)]
    [InlineData(WidgetKey.Enter, true, true, TextPress.Next)]
    [InlineData(WidgetKey.Left, true, false, TextPress.Previous)]
    [InlineData(WidgetKey.Up, true, false, TextPress.None)]
    [InlineData(WidgetKey.Enter, false, true, TextPress.Open)]
    [InlineData(WidgetKey.Right, false, true, TextPress.None)]
    [InlineData(WidgetKey.Enter, false, false, TextPress.None)]
    public void S14945_a_face_that_steps_steps_on_its_keys_else_enter_opens_its_source(WidgetKey key, bool steps, bool opens, TextPress expected)
        => Assert.Equal(expected, TextRules.Press(key, steps, opens));

    // ---- [S-14931] the line's room ------------------------------------------------------------------------

    [Fact]
    public void S14931_at_its_own_size_or_larger_the_line_takes_the_room_less_its_lead()
    {
        var lead = TextRules.LeadRoom(lead: true);

        Assert.Equal(20 + FamilySpace.GlyphGap, lead);
        Assert.Equal(216 - lead, TextRules.Room(216, 28, 1, lead: true));
        Assert.Equal(216 - lead, TextRules.Room(216, 400, 1, lead: true));
        Assert.Equal(216, TextRules.Room(216, 400, 1, lead: false));

        // A text that stands whole stays whole however tall the room ("Overcast" in 240 x 130).
        Assert.Equal(80, TextRules.Room(216, 400, 1, lead: false, natural: 80), 6);
    }

    [Fact]
    public void S15720_a_one_line_text_shrinks_to_stand_whole_down_to_the_floor_and_is_cut_only_past_it()
    {
        var floor = ScaleFloor.Least(TextRules.Step.FontSize);

        // 300 wide stands whole in 216 at 0.72, over the floor: its whole width, whatever the height.
        Assert.Equal(300, TextRules.Room(216, 80, 1, lead: false, natural: 300), 6);
        Assert.Equal(300, TextRules.Room(216, 600, 1, lead: false, natural: 300), 6);

        // 1000 would stand whole only under the floor: cut at the floor, the same at every height over it.
        Assert.Equal(216 / floor, TextRules.Room(216, 80, 1, lead: false, natural: 1000), 6);
        Assert.Equal(216 / floor, TextRules.Room(216, 600, 1, lead: false, natural: 1000), 6);

        // A kind of more lines wraps first, as before.
        Assert.Equal(216, TextRules.Room(216, 400, 2, lead: false, natural: 1000));
    }

    [Fact]
    public void S14931_a_shorter_room_scales_the_face_down_so_its_line_may_be_as_long_as_the_width_holds_at_that_scale()
    {
        var half = TextRules.Ink(1) / 2;

        Assert.Equal(432, TextRules.Room(216, half, 1, lead: false), 6);

        // Never past the legibility floor's scale: 9 of the step's 20.
        Assert.Equal(216 / ScaleFloor.Least(FamilyType.TitleSize), TextRules.Room(216, 1, 1, lead: false), 6);
    }

    [Fact]
    public void S14931_a_room_not_laid_out_is_unbounded()
    {
        Assert.Equal(double.PositiveInfinity, TextRules.Room(0, 28, 1, lead: true));
        Assert.Equal(double.PositiveInfinity, TextRules.Room(216, double.NaN, 1, lead: true));
    }

    [Fact]
    public void S14931_somebody_elses_text_is_one_line()
    {
        Assert.Equal("Rain in 15 min", TextRules.Line("  Rain \r\n in\t15   min "));
        Assert.Equal(string.Empty, TextRules.Line(" \n "));
        Assert.Equal(string.Empty, TextRules.Line(null));
    }

    // ---- [S-14932] none --------------------------------------------------------------------------------------

    [Fact]
    public void S15713_a_kind_without_words_for_none_draws_its_reading_as_dashes_never_its_why()
    {
        Assert.Equal(("--", false), TextRules.Drawn(TextShown.None("Can't reach the service"), string.Empty));
        Assert.Equal(("--", false), TextRules.Drawn(TextShown.None(), "   "));
    }

    [Fact]
    public void S15713_dashes_stand_as_large_as_the_line_they_stand_for()
    {
        Assert.Equal(92 / TextRules.Ink(1), TextRules.DashScale(92, 1), 6);
        Assert.Equal(ScaleFloor.Least(TextRules.Step.FontSize), TextRules.DashScale(1, 1));
        Assert.Equal(double.PositiveInfinity, TextRules.DashScale(double.NaN, 1));
    }

    [Theory]
    [InlineData(240, 52, 1, false)] // a new one-line text: no room under its line (the tooltip)
    [InlineData(330, 140, 1, true)]
    [InlineData(600, 200, 1, true)]
    [InlineData(330, 75, 1, false)] // 51 down: its 28 line and the band (24) need 52
    [InlineData(330, 76, 1, true)]
    [InlineData(330, 100, 3, false)] // three lines (84) over the band
    [InlineData(110, 200, 1, false)] // 86 across: under a sentence's room
    public void S15710_a_text_says_why_at_its_foot_where_its_inset_holds_its_lines_over_the_line(double width, double height, int lines, bool says)
        => Assert.Equal(says, TextRules.SaysWhy(width, height, lines));

    [Fact]
    public void S14932_no_text_is_the_kinds_words_for_none_unavailable()
    {
        Assert.Equal(("No album", false), TextRules.Drawn(TextShown.None("Nothing playing"), "No album"));
        Assert.Equal(("No album", false), TextRules.Drawn(new TextShown("   "), "No album"));
    }

    [Fact]
    public void S14932_a_text_is_drawn_as_its_read_says()
    {
        Assert.Equal(("Long Winter", true), TextRules.Drawn(new TextShown("Long  Winter"), "No album"));
        Assert.Equal(("Nothing playing", false), TextRules.Drawn(new TextShown("Nothing playing", false), string.Empty));
    }

    // ---- [S-14934] the kind ----------------------------------------------------------------------------------

    [Fact]
    public void S14934_a_kind_knows_its_config_type_and_states_its_lead_and_tone()
    {
        var kind = Kind();

        Assert.Equal(typeof(Text), kind.ConfigType);
        Assert.True(kind.Lead);
        Assert.Equal(TextTone.Primary, kind.Tone);
        Assert.Equal(FamilyType.Title, TextRules.StepOf(TextTone.Primary));
        Assert.False(TextRules.StepOf(TextTone.Secondary).SemiBold);
    }

    // ---- [S-14935] what a click opens ------------------------------------------------------------------------

    [Fact]
    public void S14935_the_player_is_the_app_the_text_came_from_and_nothing_without_one()
    {
        var open = TextOpens.Player.Target(new Text(), new TextShown("Northern Lights") { Owner = "Spotify.exe" });

        Assert.Equal(CardOpenKind.App, open?.Kind);
        Assert.Equal("Spotify.exe", open?.Value);
        Assert.Null(TextOpens.Player.Target(new Text(), new TextShown("Northern Lights")));
        Assert.Null(TextOpens.Player.Target(new Text(), new TextShown("x") { Owner = "a&b" }));
    }

    [Fact]
    public void S14935_the_weather_is_the_metrics_forecast_for_the_place()
    {
        Assert.Equal(MetricOpens.Weather.Label, TextOpens.Weather.Label);
        Assert.Null(TextOpens.Weather.Target(new Text(), new TextShown("Rain in 15 min")));
    }

    // ---- [S-15716] why, beside the face ----------------------------------------------------------------------

    [Theory]
    [InlineData(98, 32, 12, 130, 74.0)] // 122 x 32: "--" 12 wide, the rest after a 12 gap, the sentence cut
    [InlineData(216, 52, 12, 130, 130.0)] // 240 x 52: the sentence whole
    [InlineData(98, 20, 12, 130, null)] // under a Caption line's height
    [InlineData(80, 52, 12, 130, null)] // under ten characters of room
    public void S15716_a_card_too_short_for_the_why_under_its_face_says_it_beside_it(double width, double height, double face, double sentence, double? beside)
        => Assert.Equal(beside, TextRules.WhyBeside(width, height, face, sentence));

    /// <summary>
    /// [S-16445] A text face that says why at its foot stands on its why's line, the two one block: the height the width
    /// leaves goes alike over the face and under the line, never between them; a "--" held to its scale leaves what that
    /// scale leaves.
    /// </summary>
    [Fact]
    public void S16445_the_face_and_its_why_stand_centred_together()
    {
        // 216 x 152 of room (a 240 x 200 card less its inset and the why's band): a name 60 wide with 14 of ink, the width
        // stops it at 3.6 (50.4 of ink), so 101.6 is left: 50.8 over the name and under the why.
        Assert.Equal(50.8, WhyLine.Spare(216, 152, 60, 14), 6);

        // The height stops it: nothing left.
        Assert.Equal(0, WhyLine.Spare(216, 40, 60, 14), 6);

        // Held to a scale of 2 ("--"): 28 of ink in 152, 62 over and under.
        Assert.Equal(62, WhyLine.Spare(216, 152, 30, 14, most: 2), 6);
    }
    // ---- [S-14946]..[S-14949] a face's own type, lead, band and size ---------------------------------------

    private static readonly TextType Strip = new(FamilyType.BodyStrong, ColourRole.TextSecondary, 16, FamilyType.Caption, ColourRole.TextTertiary);

    [Theory]
    [InlineData(216, 28, 1, true, 90)]
    [InlineData(216, 28, 1, false, 90)]
    [InlineData(216, 80, 2, true, double.NaN)]
    [InlineData(100, 40, 1, true, 400)]
    public void S14946_a_face_without_a_type_has_its_kinds_room_and_lead(double width, double height, int lines, bool lead, double natural)
    {
        var face = new TextFace(lines, lead);
        Assert.Equal(TextRules.Room(width, height, lines, lead, natural), TextRules.Room(width, height, face, natural));
        Assert.Equal(TextRules.LeadRoom(lead), TextRules.LeadRoom(face));
        Assert.Equal(TextRules.StepOf(TextTone.Secondary), TextRules.StepOf(face, TextTone.Secondary));
        Assert.Equal(TextRules.UnderStep, TextRules.UnderStepOf(face));
        Assert.Equal(FamilySpace.Inset, TextRules.Over(face));
    }

    [Fact]
    public void S14946_a_face_of_its_own_type_draws_on_its_step_with_its_lead()
    {
        var face = new TextFace(1, Lead: true) { Type = Strip };
        Assert.Equal(FamilyType.BodyStrong, TextRules.StepOf(face, TextTone.Primary));
        Assert.Equal(FamilyType.Caption, TextRules.UnderStepOf(face));
        Assert.Equal(16 + FamilySpace.GlyphGap, TextRules.LeadRoom(face));
        Assert.Equal(0, TextRules.LeadRoom(face with { Lead = false }));

        // A short line in a room twice its ink's height on its own step grows to twice: the room is the width at that scale.
        Assert.Equal((400 / 2.0) - 24, TextRules.Room(400, TextRules.Ink(FamilyType.BodyStrong, 1) * 2, face, 60), 6);
    }

    [Fact]
    public void S14948_a_face_with_a_band_stands_that_far_from_the_edges()
        => Assert.Equal(11, TextRules.Over(new TextFace() { Band = 11 }));

    [Fact]
    public void S14949_a_face_that_keeps_its_size_cuts_a_long_line_at_its_own_size()
    {
        var face = new TextFace(1, Lead: true) { Type = Strip, Keeps = true };
        var ink = TextRules.Ink(FamilyType.BodyStrong, 1);

        // Twice as long as the room: cut at its own size (the room less the lead), never shrunk to stand whole.
        Assert.Equal(216 - 24, TextRules.Room(216, ink, face, 400), 6);

        // The base's own rule shrinks it first (to the legibility floor), so its room is wider than the card's.
        Assert.True(TextRules.Room(216, ink, face with { Keeps = false }, 400) > 216 - 24);
    }
}
