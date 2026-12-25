using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18670]..[S-18673] [S-22520]..[S-22528] The message base: its one layout (WR-52) and its one data rule (WR-53, WR-54).</summary>
public sealed class MessageBaseTests
{
    private const string Reach = "Can't reach the service";

    private static readonly MessageLabel Retry = new(59, 47);

    /// <summary>A failed load: its ladder and Retry.</summary>
    private static readonly MessageMeasure Failed = Said([Reach, "No answer", "Failed"], action: true);

    /// <summary>The same on a card without a title bar: the widget's name first.</summary>
    private static readonly MessageMeasure Named = Failed with { Name = Text("Air quality", FamilyType.CaptionSize) };

    /// <summary>A quiet one: a sentence alone, with nothing shorter.</summary>
    private static readonly MessageMeasure Quiet = Said(["Drag desktop icons here"]) with { Pictured = false };

    /// <summary>A long sentence, a shorter one and two labels.</summary>
    private static readonly MessageMeasure Long = Said(["These accounts did not allow this widget to read this.", "Not allowed", "Denied"]) with
    {
        Labels = [new(170, 140), new(59, 45)], ActionGlyph = true,
    };

    private static readonly Dictionary<string, MessageMeasure> Every = new()
    {
        ["failed"] = Failed,
        ["failed, named"] = Named,
        ["failed, a name wider than its sentence"] = Said(["No network", "Offline"], action: true) with { Name = Text("Weather forecast", FamilyType.CaptionSize) },
        ["failed, named, two sources"] = Named with { Detail = 220 },
        ["failed, two sources"] = Failed with { Detail = 220 },
        ["failed, no glyph for its action"] = Failed with { ActionGlyph = false },
        ["quiet"] = Quiet,
        ["quiet with a detail"] = Quiet with { Detail = 90 },
        ["quiet with a picture of its own"] = Quiet with { Pictured = true },
        ["set up"] = Said(["Add an account to show your contacts", "No account"], action: true) with { Pictured = false },
        ["loading"] = Said(["Loading"]) with { Pictured = false },
        ["long"] = Long,
        ["long with a detail"] = Long with { Detail = 420 },
        ["words nobody measured"] = new([new(new(230), new(197))], 120, [Retry]),
    };

    /// <summary>Text as the view measures it: about 0.44 em a letter, broken between its words.</summary>
    private static MessageText Text(string text, double size)
        => new(Math.Ceiling(text.Length * size * 0.44), [.. text.Split(' ').Select(w => Math.Ceiling(w.Length * size * 0.44))], size * 0.3);

    private static MessageMeasure Said(string[] wordings, bool action = false)
        => new([.. wordings.Select(w => new MessageWords(Text(w, FamilyType.BodySize), Text(w, FamilyType.CaptionSize)))], 0, action ? [Retry] : [], action);

    /// <summary>
    /// What a message drawn so says: every wording from the drawn one down, since a longer one says the shorter. Without the button it has, its
    /// longer wordings and its name are left out: they give way to it ([S-22526]).
    /// </summary>
    private static IEnumerable<string> Facts(MessageLay lay, MessageMeasure m) => All(lay, m).Where(f => !Yields(lay, m) || !(f == "the name" || Longer(f)));

    private static bool Yields(MessageLay lay, MessageMeasure m) => m.Labels is { Count: > 0 } && lay.Action.Width <= 0;

    private static bool Longer(string fact) => fact.StartsWith("wording", StringComparison.Ordinal);

    private static IEnumerable<string> All(MessageLay lay, MessageMeasure m)
    {
        if (Drawn(lay).Any())
        {
            yield return "that something is the matter";
        }

        if (lay.Sentence.Width > 0 && lay.Wording >= 0)
        {
            for (var n = lay.Wording; n < m.Wordings.Count; n++)
            {
                yield return $"wording {n}";
            }

            if (lay.Glyph.Width > 0)
            {
                yield return "the picture";
            }

            if (lay.Name.Width > 0)
            {
                yield return "the name";
            }

            // The type's step is one too: no larger card sets its words smaller.
            foreach (var step in new[] { 9, 12, 14 }.Where(s => (lay.Caption ? 12 : 14) * lay.Scale >= s - 0.001))
            {
                yield return $"words of {step}";
            }
        }

        if (lay.Detail.Width > 0)
        {
            yield return "the detail";
        }

        if (lay.Action.Width > 0)
        {
            yield return "the action";
            for (var n = lay.Label; n >= 0 && n < m.Labels!.Count; n++)
            {
                yield return $"label {n}";
            }
        }
    }

    /// <summary>A trouble's mark without room for a pixel of it was drawn at a scale of nothing: its size over that was no number, and the card threw at every layout.</summary>
    [Fact]
    public void S22521_a_card_of_no_room_draws_nothing_at_a_scale_that_can_be_laid()
    {
        var said = new MessageMeasure([]);
        for (var width = 0.0; width <= 60; width += 1.5)
        {
            for (var height = 0.0; height <= 60; height += 0.5)
            {
                var lay = MessageLayout.Lay(width, height, said);
                Assert.True(lay.Scale > 0 && lay.GlyphSize >= 0 && lay.Glyph.Width >= 0 && lay.Glyph.Height >= 0, $"{width}x{height}: {lay}");
            }
        }
    }

    [Fact]
    public void S22522_a_larger_card_never_says_less()
    {
        foreach (var (state, m) in Every)
        {
            BoxWalk.Contain(state, (w, h) => Facts(MessageLayout.Lay(w, h, m), m));
        }
    }

    [Fact]
    public void S22526_without_its_button_a_larger_card_never_says_less_either()
    {
        foreach (var (state, m) in Every.Where(e => e.Value.Labels is { Count: > 0 }))
        {
            for (var width = 20.0; width <= 800; width += 10)
            {
                for (var height = 20.0; height <= 800; height += 10)
                {
                    var lay = MessageLayout.Lay(width, height, m);
                    foreach (var next in new[] { MessageLayout.Lay(width + 10, height, m), MessageLayout.Lay(width, height + 10, m) }.Where(n => Yields(lay, m) && Yields(n, m)))
                    {
                        Assert.True(!All(lay, m).Except(All(next, m)).Any(), $"{state} {width}x{height}: {lay} then {next}");
                    }
                }
            }
        }
    }

    /// <summary>
    /// A box that shows the button never loses it in a larger one. "Start a list" stood in 110x100 and in no 160x100 nor 200x50. Only where the
    /// title bar comes between the two, which is the box's alone ([S-22528]), may what is left be too low for it: under 120 high, never above.
    /// </summary>
    [Fact]
    public void S22526_a_box_that_shows_the_button_never_loses_it_in_a_larger_one()
    {
        var list = Said(["Pick or start a list kept on this PC", "No list"], action: true) with { Labels = [new(92, 76)], Pictured = false };
        MessageMeasure[] kinds = [list, list with { ActionGlyph = false }, .. Every.Values.Where(m => m.Labels is { Count: > 0 })];
        foreach (var item in new[] { HeadItem.Row(60, FamilyShape.Row1, lead: true), new HeadItem(60, 40, Own: true) })
        {
            var lost = new List<string>();
            foreach (var m in kinds)
            {
                bool Bar(double w, double h) => HeadForms.Fit(w, h, HeadLayout.NaturalBand, 90, item) == HeadForm.Bar;
                bool Acts(double w, double h) => MessageLayout.Lay(w, Bar(w, h) ? h - HeadLayout.NaturalBand : h, m).Action.Width > 0;
                for (var w = 20.0; w <= 400; w += 5)
                {
                    for (var h = 20.0; h <= 300; h += 5)
                    {
                        if (Acts(w, h) && new[] { (W: w + 5, H: h), (W: w, H: h + 5) }.Any(n => !Acts(n.W, n.H) && (Bar(n.W, n.H) == Bar(w, h) || n.H >= 120)))
                        {
                            lost.Add($"{m.Wordings[^1].Caption.Width}/{m.Labels![^1].Small}/{m.ActionGlyph} {w}x{h}");
                        }
                    }
                }
            }

            Assert.True(lost.Count == 0, $"{lost.Count}: {string.Join(", ", lost.Take(40))}");
        }

        foreach (var (w, h) in new[] { (110, 100), (160, 100), (200, 50) })
        {
            Assert.True(MessageLayout.Lay(w, h == 50 ? h : h - HeadLayout.NaturalBand, list).Action.Width > 0, $"{w}x{h}");
        }
    }

    /// <summary>"Choose a note" was in small boxes and in none of these: its words are 96 wide, the plus is not.</summary>
    [Theory]
    [InlineData(110, 100)]
    [InlineData(160, 90)]
    [InlineData(180, 90)]
    [InlineData(90, 200)]
    [InlineData(160, 100)]
    [InlineData(200, 50)]
    public void S22526_a_deleted_note_offers_another_in_every_box_from_its_first_on(double width, double height)
    {
        var note = Said(["This note was deleted", "Deleted"], action: true) with { Labels = [new(114, 96)], Pictured = false };
        foreach (var body in new[] { height, height - HeadLayout.NaturalBand }.Where(b => b >= 50))
        {
            Assert.True(MessageLayout.Lay(width, body, note).Action.Width > 0, $"{width}x{body}");
        }
    }

    [Fact]
    public void S22526_a_set_ups_button_has_a_glyph_and_no_sentence_has()
    {
        var pick = new ItemStateAction("Choose a note", () => { });
        var setup = new ItemListState(StatusKind.Setup, "Deleted", pick);
        Assert.NotNull(MessageRules.ActionGlyph(setup));
        Assert.Equal("own", MessageRules.ActionGlyph(setup with { Action = pick with { Glyph = "own" } }));
        Assert.Null(MessageRules.ActionGlyph(new ItemListState(StatusKind.Problem, "Failed", pick)));
        Assert.Null(MessageRules.ActionGlyph(setup with { Action = null }));
        Assert.Null(MessageRules.Picture(setup));
        Assert.Null(MessageRules.Mark(setup));
    }

    /// <summary>A deleted note was at 14 in 180x60 and at 12 in 200x60: the same words never stand smaller in a larger box.</summary>
    [Fact]
    public void S22522_the_same_words_never_fall_a_step_in_a_larger_box()
    {
        static double Size(MessageLay lay) => (lay.Caption ? 12 : 14) * lay.Scale;
        var note = Said(["This note was deleted", "Deleted"], action: true) with { Labels = [new(114, 96)], Pictured = false };
        foreach (var (state, m) in Every.Append(new("deleted note", note)).Append(new("deleted note, no glyph", note with { ActionGlyph = false })))
        {
            for (var width = 20.0; width <= 500; width += 5)
            {
                for (var height = 20.0; height <= 260; height += 5)
                {
                    var lay = MessageLayout.Lay(width, height, m);
                    foreach (var next in new[] { MessageLayout.Lay(width + 5, height, m), MessageLayout.Lay(width, height + 5, m) })
                    {
                        Assert.True(next.Wording != lay.Wording || Size(next) >= Size(lay) - 0.001, $"{state} {width}x{height}: {lay} then {next}");
                    }
                }
            }
        }
    }

    /// <summary>The bar stands by the box, whatever the body says: under it the message takes the wording that fits there.</summary>
    [Fact]
    public void S22528_under_a_title_bar_the_message_says_what_the_body_holds()
    {
        var band = HeadLayout.NaturalBand;
        foreach (var item in new[] { HeadItem.Row(60, FamilyShape.Row1, lead: true), new HeadItem(60, 40, Own: true) })
        {
            HeadForm Form(double w, double h) => HeadForms.Fit(w, h, band, 90, item);
            MessageLay At(double w, double h, MessageMeasure m) => MessageLayout.Lay(w, Form(w, h) == HeadForm.Bar ? h - band : h, m);
            foreach (var (state, m) in Every)
            {
                // Two cards alike in their bar: the larger says all the smaller does.
                foreach (var bar in new[] { true, false })
                {
                    var said = new Dictionary<(double W, double H), HashSet<string>>();
                    for (var w = 20.0; w <= 800; w += 10)
                    {
                        for (var h = 20.0; h <= 800; h += 10)
                        {
                            if (Form(w, h) == HeadForm.Bar == bar)
                            {
                                said[(w, h)] = [.. Facts(At(w, h, m), m)];
                            }
                        }
                    }

                    Assert.NotEmpty(said);
                    foreach (var ((w, h), facts) in said)
                    {
                        Assert.True(facts.Count > 0, $"{state} {w}x{h} is empty");
                        foreach (var next in new[] { (w + 10, h), (w, h + 10) })
                        {
                            Assert.True(!said.TryGetValue(next, out var more) || facts.IsSubsetOf(more), $"{state}: {w}x{h} says more than {next}");
                        }
                    }
                }
            }
        }

        var under = MessageLayout.Lay(200, 100 - band, Failed);
        Assert.Equal((HeadForm.Bar, 0, true), (HeadForms.Fit(200, 100, band, 90, new HeadItem(60, 40, Own: true)), under.Wording, under.Action.Width > 0));
    }

    [Fact]
    public void S22524_every_part_stands_inside_every_card_centred_on_a_step_and_apart()
    {
        foreach (var (state, m) in Every)
        {
            for (var width = 20.0; width <= 800; width += 10)
            {
                for (var height = 20.0; height <= 800; height += height < 200 ? 10 : 100)
                {
                    var lay = MessageLayout.Lay(width, height, m);
                    var at = $"{state} {width}x{height} {lay}";
                    var boxes = Drawn(lay).ToList();
                    Assert.True(boxes.Count > 0, at);
                    var (across, down) = (FamilySpace.CentredInsetAt(width) - 0.01, FamilySpace.CentredInsetAt(height) - 0.01);
                    Assert.True(boxes.All(b => b.X >= across && b.Right <= width - across && b.Y >= down && b.Bottom <= height - down), at);

                    var block = lay.Block;
                    Assert.True(Math.Abs(width - block.Right - block.X) < 0.01 && Math.Abs(height - block.Bottom - block.Y) < 0.01, at);

                    // One of the family's sizes; under them only the shortest words, or the mark.
                    Assert.True(lay.Scale is > 0 and <= 1, at);
                    Assert.True(lay.Scale >= 0.999 || lay is { Form: MessageForm.Icon or MessageForm.Dash or MessageForm.Text, Says: <= 1 }, at);
                    Assert.True(lay.GlyphSize is 0 or 16 or 32 || lay.Form == MessageForm.Icon, at);
                    Assert.True(lay.Form != MessageForm.Icon || lay.GlyphSize is >= ScaleFloor.Glyph and <= 16, at);
                    Assert.True(lay.Form == MessageForm.Icon || lay.Scale >= 0.999 || Math.Abs((lay.Caption ? 12 : 14) * lay.Scale - ScaleFloor.Text) < 0.001, at);

                    // The picture beside the sentence alone, at its own step; the button beside every wording.
                    Assert.True(lay.Form == MessageForm.Icon || lay.GlyphSize == 0 || (lay.Wording == 0 && !lay.Caption), at);
                    Assert.True(lay.Action.Width <= 0 || Math.Abs(lay.Action.Width - m.Action(lay.Label, lay.Small)) < 0.01, at);
                    for (var i = 0; i < boxes.Count; i++)
                    {
                        for (var j = i + 1; j < boxes.Count; j++)
                        {
                            Assert.True(boxes[i].Right <= boxes[j].X + 0.01 || boxes[j].Right <= boxes[i].X + 0.01
                                || boxes[i].Bottom <= boxes[j].Y + 0.01 || boxes[j].Bottom <= boxes[i].Y + 0.01, at);
                        }
                    }
                }
            }
        }
    }

    /// <summary>The boxes the reviews found blank, low or with a lone large glyph.</summary>
    [Theory]
    [InlineData(20, 20, MessageForm.Icon, -1)]
    [InlineData(40, 20, MessageForm.Text, 2)]
    [InlineData(80, 20, MessageForm.Text, 1)]
    [InlineData(200, 20, MessageForm.Text, 0)]
    [InlineData(300, 30, MessageForm.Line, 0)]
    [InlineData(300, 60, MessageForm.Line, 0)]
    [InlineData(110, 100, MessageForm.Stack, 0)]
    [InlineData(300, 160, MessageForm.Stack, 0)]
    [InlineData(800, 800, MessageForm.Stack, 0)]
    public void S22522_a_failed_load_says_so_in_words_from_40_wide_up(double width, double height, MessageForm form, int wording)
    {
        var lay = MessageLayout.Lay(width, height, Failed);
        Assert.True((form, wording) == (lay.Form, lay.Wording), lay.ToString());
    }

    [Fact]
    public void S22524_every_word_stands_on_a_type_step_in_the_least_boxes()
    {
        // "Nothing" and "Loading" stood at 8.5 and 8.7 in 40x20: the mark stands there, and the word from the first box that holds it at 9.
        // "No contacts" stood at 11.6 in 80x20: 9 until 12 fits.
        double[] steps = [9, 12, 14, 20];
        foreach (var (state, m) in Every)
        {
            for (var width = 20.0; width <= 130; width++)
            {
                for (var height = 20.0; height <= 60; height++)
                {
                    var lay = MessageLayout.Lay(width, height, m);
                    var size = (lay.Caption ? 12 : 14) * lay.Scale;
                    Assert.True(lay.Form == MessageForm.Icon || steps.Any(s => Math.Abs(size - s) < 0.001), $"{state} {width}x{height}: {size}");
                }
            }
        }

        foreach (var word in (double[])[30, 42, 43.5, 45, 60])
        {
            var m = new MessageMeasure([new(new(word * 14 / 12), new(word))]);
            var inset = 2 * FamilySpace.CentredInsetAt(40);
            Assert.Equal(word * 9 / 12 <= 40 - inset, MessageLayout.Lay(40, 20, m).Form == MessageForm.Text);
        }
    }

    [Fact]
    public void S22521_the_mark_stands_alone_only_where_no_wording_does()
    {
        Assert.Equal(16, MessageLayout.Lay(20, 20, Failed).GlyphSize);
        foreach (var (state, m) in Every)
        {
            for (var width = 20.0; width <= 100; width += 10)
            {
                for (var height = 20.0; height <= 100; height += 10)
                {
                    var least = m.Wordings.Min(w => w.Caption.Width) * ScaleFloor.Text / FamilyType.CaptionSize;
                    var fits = least <= width - (2 * FamilySpace.CentredInsetAt(width));
                    Assert.True(!fits || MessageLayout.Lay(width, height, m).Form is not (MessageForm.Icon or MessageForm.Dash), $"{state} {width}x{height}");
                }
            }
        }
    }

    [Fact]
    public void S22525_it_stacks_where_the_card_holds_the_stack_and_lies_in_a_line_where_it_does_not()
    {
        // Owner, 2026-12-10, WR-52: "V3 Stacked centred ... but it switches to the row form whenever the card is under about 100 tall".
        var stack = MessageLayout.Lay(300, 200, Failed);
        Assert.Equal((MessageForm.Stack, 1.0, MessageLayout.Glyph, false), (stack.Form, stack.Scale, stack.GlyphSize, stack.Small));
        Assert.True(stack.Glyph.Bottom <= stack.Sentence.Y && stack.Sentence.Bottom <= stack.Action.Y, "glyph over sentence over action");

        var line = MessageLayout.Lay(300, 60, Failed);
        Assert.Equal((MessageForm.Line, MessageLayout.SmallGlyph, 1, false), (line.Form, line.GlyphSize, line.SentenceLines, line.Caption));
        Assert.True(line.Glyph.Right <= line.Sentence.X && line.Sentence.Right <= line.Action.X, "glyph, sentence, action");
        Assert.True(MessageLayout.Lay(300, 30, Failed) is { Form: MessageForm.Line, Small: true });
    }

    [Fact]
    public void S22524_a_large_card_does_not_grow_the_message()
    {
        var natural = MessageLayout.Lay(300, 200, Failed);
        var large = MessageLayout.Lay(3000, 3000, Failed);
        Assert.Equal((natural.Block.Width, natural.Block.Height), (large.Block.Width, large.Block.Height));
    }

    [Fact]
    public void S22526_the_action_takes_a_shorter_label_then_its_glyph_and_is_never_cut()
    {
        MessageLay At(double width) => MessageLayout.Lay(width, 400, Long);
        Assert.Equal((0, true), (At(400).Label, At(400).Action.Width > 0));
        Assert.Equal((1, true), (At(120).Label, At(120).Action.Width > 0));

        // No room for a word of it, but for a square.
        var glyph = MessageLayout.Lay(60, 400, Failed with { Labels = [new(90, 80)] });
        Assert.Equal((-1, MessageLayout.SmallActionHeight), (glyph.Label, glyph.Action.Width));
        Assert.Equal(default, MessageLayout.Lay(60, 400, Failed with { Labels = [new(90, 80)], ActionGlyph = false }).Action);
    }

    [Fact]
    public void S22523_a_wording_no_shorter_than_the_one_before_is_never_drawn()
    {
        // A language whose sentence is shorter than the short word: the sentence stands at every size.
        var m = Said(["Kein Netz", "Not connected"]);
        for (var width = 40.0; width <= 300; width += 10)
        {
            Assert.True(MessageLayout.Lay(width, 60, m).Wording is 0 or -1, $"{width}");
        }
    }

    [Fact]
    public void S22523_every_shared_state_says_itself_shorter()
    {
        foreach (var status in Enum.GetValues<FetchStatus>().Where(s => s != FetchStatus.Ok))
        {
            var words = FetchState.Wordings(Locale.En, status);
            Assert.All(words, w => Assert.False(string.IsNullOrWhiteSpace(w)));
            Assert.True(words.Zip(words.Skip(1)).All(p => p.Second.Length < p.First.Length), string.Join(" / ", words));
            Assert.True(words[^1].Length <= 10, $"{status}: {words[^1]}");
        }

        Assert.Equal(["Can't reach the service", "No answer", "Failed"], FetchState.Wordings(Locale.En, FetchStatus.Unreachable));
        var state = new ItemListState(StatusKind.Empty, "No pictures here.\nPick another.") { Shorter = ["No pictures", ""] };
        Assert.Equal(["No pictures here, pick another", "No pictures"], state.Wordings);
    }

    [Theory]
    [InlineData(KitScreenKind.Empty, "Nothing")]
    [InlineData(KitScreenKind.NoMatch, "Nothing")]
    [InlineData(KitScreenKind.Problem, "Failed")]
    [InlineData(KitScreenKind.AccountsGone, "Signed out")]
    [InlineData(KitScreenKind.SignInRequired, "Sign in")]
    [InlineData(KitScreenKind.Forbidden, "Denied")]
    public void S22523_a_screen_whose_widget_gave_no_short_words_has_its_kinds(KitScreenKind kind, string least)
    {
        var screen = new KitScreen(kind, "Pick or start a list kept on this PC.", false, []);
        Assert.Equal(least, screen.ShorterIn(Locale.En)[^1]);
        Assert.Equal(["No list"], (screen with { Shorter = ["No list"] }).ShorterIn(Locale.En));
    }

    [Fact]
    public void S22523_only_an_empty_list_says_nothing()
    {
        // "Nothing" stood for a missing permission, a Windows too old and a list to pick.
        Assert.Empty(KitScreen.Of(new KitStated("Windows has not been asked yet.", Problem: false)).ShorterIn(Locale.En));
        Assert.Empty((new KitScreen(KitScreenKind.Empty, "Pick or start a list.", false, []) { Fix = new KitFix("Start a list", () => { }) }).ShorterIn(Locale.En));
        Assert.Equal(["Not allowed"], KitScreen.Of(new KitStated("Windows has not been asked yet.", Problem: false) { Shorter = ["Not allowed"] }).ShorterIn(Locale.En));
        Assert.Equal(["Failed"], KitScreen.Of(new KitStated("The address is refused.")).ShorterIn(Locale.En));
    }

    [Fact]
    public void S22523_a_kind_hands_down_its_own_words_for_an_empty_list()
    {
        KitScreen Empty(IReadOnlyList<string>? shorter) => KitScreens.Decide(Locale.En, null, [], [new KitOutcome(null, FetchStatus.Empty)], 0, "No messages in Inbox.", emptyShorter: shorter);
        Assert.Equal(["0 unread", "0"], Empty(["0 unread", "0"]).ShorterIn(Locale.En));
        Assert.Equal(["Nothing"], Empty([]).ShorterIn(Locale.En));
        Assert.Equal(["Nothing"], Empty(null).ShorterIn(Locale.En));

        // The least card has the figure, not the mark.
        var m = Said(["No messages in Inbox.", "0 unread", "0"]);
        Assert.Equal((MessageForm.Text, 2), (MessageLayout.Lay(20, 20, m).Form, MessageLayout.Lay(20, 20, m).Wording));
        Assert.Equal(1, MessageLayout.Lay(80, 20, m).Wording);
    }

    [Fact]
    public void S22529_without_a_network_the_message_has_the_networks_picture()
    {
        KitScreen Screen(params FetchStatus[] each) => KitScreens.Decide(Locale.En, null, [], [.. each.Select((s, n) => new KitOutcome($"{n}", s))], 0, "None");
        Assert.True(Screen(FetchStatus.Offline).Offline);
        Assert.True(Screen(FetchStatus.Offline, FetchStatus.Offline).Offline);
        Assert.False(Screen(FetchStatus.Offline, FetchStatus.Unreachable).Offline);
        Assert.False(Screen(FetchStatus.Empty).Offline);
        Assert.Null(MessageRules.Picture(offline: false));
        Assert.NotNull(MessageRules.Picture(offline: true));
    }

    [Fact]
    public void S22529_a_trouble_has_its_picture_and_never_the_kinds()
    {
        Assert.NotNull(MessageRules.Mark(new ItemListState(StatusKind.Problem, "Why.")));
        Assert.Equal(MessageRules.Mark(new ItemListState(StatusKind.Problem, "Why.")), MessageRules.Picture(new ItemListState(StatusKind.Problem, "Why.")));
        foreach (var tone in Enum.GetValues<StatusKind>())
        {
            Assert.Equal("own", MessageRules.Picture(new ItemListState(tone, "Why.") { Picture = "own" }));
        }
    }

    [Theory]
    [InlineData(StatusKind.Empty)]
    [InlineData(StatusKind.Setup)]
    public void S22529_loading_an_empty_list_and_a_set_up_have_no_picture(StatusKind tone)
        => Assert.Null(MessageRules.Picture(new ItemListState(tone, "Why.")));

    [Fact]
    public void S22521_a_mark_stands_on_a_trouble_alone_at_every_size()
    {
        // Two reviews found a grey (i) on "No habits yet." and on "No output device".
        foreach (var (state, m) in Every)
        {
            var glyphs = 0;
            for (var width = 20.0; width <= 800; width += 10)
            {
                for (var height = 20.0; height <= 400; height += 10)
                {
                    var lay = MessageLayout.Lay(width, height, m);
                    glyphs += lay.Glyph.Width > 0 ? 1 : 0;
                    Assert.True(lay.Form != (m.Pictured ? MessageForm.Dash : MessageForm.Icon), $"{state} {width}x{height}");
                    Assert.True(lay.Form != MessageForm.Dash || lay is { Wording: -1, Sentence.Width: > 0, Action.Width: 0 }, $"{state} {width}x{height}");
                }
            }

            Assert.True(glyphs > 0 == m.Pictured, $"{state}: {glyphs}");
            Assert.Equal(m.Pictured ? MessageForm.Icon : MessageForm.Dash, MessageLayout.Lay(20, 20, m).Form);
        }
    }

    [Fact]
    public void S22530_a_sentence_that_names_nothing_has_the_widgets_name_before_it()
    {
        var state = new ItemListState(StatusKind.Problem, Reach) { Shorter = ["Failed"], Nameless = true };
        Assert.Equal(["Air quality: Can't reach the service", Reach, "Failed"], state.Said(Locale.En, "Air quality"));
        Assert.Equal(state.Wordings, state.Said(Locale.En, null));
        Assert.Equal(state.Wordings, state.Said(Locale.En, " "));
        Assert.Equal(state.Wordings, (state with { Nameless = false }).Said(Locale.En, "Air quality"));

        // A source's own name is one already, and so are several ("World News and 2 more").
        KitScreen Screen(params string?[] owners) => KitScreens.Decide(Locale.En, null, [], [.. owners.Select(o => new KitOutcome(o, FetchStatus.Unreachable))], 0, "None");
        Assert.Equal([true, false, false], new[] { Screen((string?)null).Nameless, Screen("Work").Nameless, Screen("Work", "Home").Nameless });
    }

    [Theory]
    [InlineData(300, 30, false, true)]
    [InlineData(110, 60, true, true)]
    [InlineData(80, 60, true, false)]
    [InlineData(110, 100, true, true)]
    [InlineData(300, 60, true, true)]
    [InlineData(300, 130, true, true)]
    [InlineData(20, 20, false, false)]
    public void S22530_the_name_stands_over_the_sentence_where_two_lines_fit(double width, double height, bool name, bool action)
    {
        var m = Said(["No network", "Offline"], action: true) with { Name = Text("Meeting", FamilyType.CaptionSize) };
        var lay = MessageLayout.Lay(width, height, m);
        Assert.True((name, action) == (lay.Name.Width > 0, lay.Action.Width > 0), lay.ToString());
        Assert.True(!name || lay.Name.Bottom <= lay.Sentence.Y + 0.01, lay.ToString());
    }

    [Fact]
    public void S22526_the_button_stands_from_the_box_its_shortest_words_and_it_fit()
    {
        foreach (var (state, m) in Every.Where(e => e.Value.Labels is { Count: > 0 }))
        {
            var word = m.Wordings.Min(w => w.Caption.Width);
            var button = m.ActionGlyph ? MessageLayout.SmallActionHeight : m.Labels!.Min(l => l.Small);
            for (var width = 20.0; width <= 400; width += 5)
            {
                for (var height = 20.0; height <= 200; height += 2)
                {
                    var (across, down) = (width - (2 * FamilySpace.CentredInsetAt(width)), height - (2 * FamilySpace.CentredInsetAt(height)));
                    var beside = word + FamilySpace.ColumnGap + button <= across && down >= MessageLayout.SmallActionHeight;
                    var under = Math.Max(word, button) <= across
                        && FamilyType.Caption.LineHeight + FamilySpace.S1 + MessageLayout.SmallActionHeight <= height - (2 * FamilySpace.InsetAt(height));
                    var lay = MessageLayout.Lay(width, height, m);
                    Assert.True(lay.Action.Width > 0 || !(beside || under), $"{state} {width}x{height}: {lay}");
                }
            }
        }
    }

    /// <summary>Two reviews' boxes: a set-up and a failed load stood in 110x100 and 160x90 without their button.</summary>
    [Theory]
    [InlineData(110, 100)]
    [InlineData(160, 90)]
    public void S22526_a_small_card_under_its_title_bar_keeps_the_button(double width, double height)
    {
        var note = Said(["This note was deleted", "Deleted"], action: true) with { Labels = [new(104, 86)], ActionGlyph = false, Pictured = false };
        foreach (var m in new[] { note, Failed })
        {
            Assert.True(MessageLayout.Lay(width, height - HeadLayout.NaturalBand, m) is { Label: 0, Action.Width: > 0, Scale: 1 });
        }
    }

    [Fact]
    public void S22530_the_name_comes_before_the_longer_wordings()
    {
        for (var width = 20.0; width <= 800; width += 10)
        {
            for (var height = 20.0; height <= 400; height += 10)
            {
                var lay = MessageLayout.Lay(width, height, Named);
                var strip = height - (2 * FamilySpace.CentredInsetAt(height)) < 36;
                Assert.True(strip ? lay.Name.Width <= 0 : lay.Name.Width > 0 || lay.Wording is -1 or 2, $"{width}x{height}: {lay}");
                Assert.Equal(0, MessageLayout.Lay(width, height, Failed).Name.Width);
            }
        }
    }

    [Fact]
    public void S22525_two_kinds_in_one_box_have_one_form()
    {
        // No network, no account, a missing folder: the look came out by the sentence's length.
        MessageMeasure[] alike = [Said(["No network"], action: true), Said(["Can't reach this"], action: true), Said(["That folder is gone"], action: true)];
        foreach (var pictured in new[] { true, false })
        {
            for (var width = 300.0; width <= 800; width += 10)
            {
                for (var height = 30.0; height <= 400; height += 2)
                {
                    var looks = alike.Select(m => MessageLayout.Lay(width, height, m with { Pictured = pictured }))
                        .Select(l => (l.Form, l.GlyphSize, l.Small, l.Caption, l.SentenceLines)).Distinct().ToList();
                    Assert.True(looks.Count == 1, $"{width}x{height}: {string.Join(" / ", looks)}");
                }
            }
        }

        // The natural size: a stack under a title bar as without one.
        Assert.Equal(MessageForm.Stack, MessageLayout.Lay(300, 130, Failed).Form);
        Assert.Equal(MessageForm.Stack, MessageLayout.Lay(300, 130 - HeadLayout.NaturalBand, Failed).Form);
    }

    [Theory]
    [InlineData("No messages in Inbox.", "No messages in Inbox")]
    [InlineData("Loading\u2026", "Loading")]
    [InlineData("Loading...", "Loading")]
    [InlineData("Could not read that folder. See themia.log.", "Could not read that folder")]
    [InlineData("Nothing open. All done.", "Nothing open, all done")]
    [InlineData("No pictures here.\nPick another.", "No pictures here, pick another")]
    [InlineData("Not asked yet. Windows decides.", "Not asked yet, Windows decides")]
    [InlineData("Updated 38 min. ago", "Updated 38 min. ago")]
    [InlineData("example.com did not answer", "example.com did not answer")]
    [InlineData("Is it on? Try again.", "Is it on? Try again")]
    [InlineData("\u8aad\u3081\u307e\u305b\u3093\u3002\u78ba\u8a8d\u3002", "\u8aad\u3081\u307e\u305b\u3093\uff0c\u78ba\u8a8d")]
    [InlineData("", "")]
    public void S22532_a_message_has_no_closing_stop_and_two_sentences_are_one(string given, string said)
    {
        Assert.Equal(said, MessageWriting.OnCard(given, Locale.En));
        Assert.Equal(said, MessageWriting.OnCard(said, Locale.En));
    }

    [Fact]
    public void S22532_german_keeps_its_capitals()
        => Assert.Equal("Keine Bilder, Ordner w\u00e4hlen", MessageWriting.OnCard("Keine Bilder. Ordner w\u00e4hlen.", Locale.De));

    [Fact]
    public void S22532_a_state_with_a_step_for_the_user_is_a_set_up()
    {
        var fix = new KitFix("Allow", () => { });
        Assert.Equal(MessageCase.Setup, MessageRules.Of(KitScreen.Of(new KitStated("Not allowed yet", Problem: false) { Fix = fix })));
        Assert.Equal(MessageCase.Quiet, MessageRules.Of(KitScreen.Of(new KitStated("Needs a newer Windows", Problem: false))));
        Assert.Equal(MessageCase.Problem, MessageRules.Of(KitScreen.Of(new KitStated("Failed") { Fix = KitFix.Retry(() => { }) })));
    }

    [Fact]
    public void S22533_a_stated_set_up_is_quiet_with_the_main_action()
    {
        var fix = new KitFix("Allow", () => { });

        // Said alone it is one: the record's default is a problem.
        foreach (var stated in new[] { new KitStated("Not asked yet") { Setup = true }, new KitStated("Off in Windows", Problem: false) { Setup = true, Fix = fix } })
        {
            var screen = KitScreen.Of(stated with { Shorter = ["Off"] });
            var tone = MessageRules.Tone(MessageRules.Of(screen));
            Assert.Equal((MessageCase.Setup, StatusKind.Setup, true), (MessageRules.Of(screen), tone, StatusRules.Look(tone).MainAction));
            Assert.Null(MessageRules.Picture(new ItemListState(tone, screen.Sentence)));
            Assert.Equal(stated.Fix, screen.Fix);
            Assert.Equal(["Off"], screen.ShorterIn(Locale.En));
            Assert.Empty(KitScreen.Of(stated).ShorterIn(Locale.En));
        }
    }

    [Fact]
    public void S22532_loading_and_retry_are_one_word_everywhere()
    {
        Assert.Equal(["Loading"], ItemListState.Loading().Wordings);
        Assert.Equal((StatusKind.Empty, "Retry"), (ItemListState.Loading().Kind, ItemStateAction.Retry(() => { }).Label));
        Assert.Equal(["Not set up"], FetchState.Shorter(Locale.En, FetchStatus.NotConfigured));
    }

    [Fact]
    public void S22525_a_stack_keeps_the_cards_inset_over_and_under_it()
    {
        foreach (var (state, m) in Every)
        {
            for (var width = 20.0; width <= 800; width += 10)
            {
                for (var height = 20.0; height <= 400; height += 10)
                {
                    var lay = MessageLayout.Lay(width, height, m);
                    Assert.True(lay.Form != MessageForm.Line || lay.GlyphSize == 0 || lay.SentenceLines <= MessageLayout.BesideLines, $"{state} {width}x{height} {lay}");
                    Assert.True(lay.Form != MessageForm.Line || lay.SentenceLines <= MessageLayout.PictureLines, $"{state} {width}x{height} {lay}");
                    Assert.True(lay.Form != MessageForm.Stack || height - lay.Block.Bottom >= FamilySpace.InsetAt(height) - 0.01, $"{state} {width}x{height} {lay}");
                }
            }
        }
    }

    [Theory]
    [InlineData("That folder could not be read.", 100)]
    [InlineData("Add an account to show your contacts", 110)]
    public void S22526_a_small_square_keeps_the_action_under_a_sentence_of_three_lines(string sentence, double width)
    {
        var lay = MessageLayout.Lay(width, 100, Said([sentence, "Failed"], action: true));
        Assert.Equal((MessageForm.Stack, 0, true), (lay.Form, lay.Wording, lay.Action.Width > 0));
    }

    [Fact]
    public void S22525_the_sentence_wraps_between_its_words_and_no_line_is_cut()
    {
        var text = new MessageText(230, [52, 38, 24, 48, 48], 5);
        Assert.Equal(text.Width, MessageLayout.Wrapped(text, 1));

        // "Couldn't reach the" 124, "weather service" 101: a spare one for the text's own rounding.
        Assert.InRange(MessageLayout.Wrapped(text, 2), 124, 127);
        Assert.True(MessageLayout.Wrapped(text, 8) >= text.Words!.Max());
    }

    [Theory]
    [InlineData(FetchStatus.Offline)]
    [InlineData(FetchStatus.Unreachable)]
    [InlineData(FetchStatus.RateLimited)]
    [InlineData(FetchStatus.SignInRequired)]
    [InlineData(FetchStatus.Forbidden)]
    [InlineData(FetchStatus.BadResponse)]
    public void S18672_data_from_before_and_a_refresh_that_failed_keep_the_face_with_the_corner_glyph(FetchStatus status)
    {
        // Owner, 2026-12-10, WR-54: "they should as good as possible keep their old state and keep showing it with a little
        // warning icon somewhere".
        Assert.Equal(MessageCase.Stale, MessageRules.Of(status, held: true, list: true));
        Assert.Equal(MessageCase.Stale, MessageRules.Of(status, held: true, list: false));
        Assert.False(MessageRules.ShowsMessage(MessageCase.Stale));
    }

    [Theory]
    [InlineData(FetchStatus.Ok)]
    [InlineData(FetchStatus.Loading)]
    [InlineData(FetchStatus.Empty)]
    public void S18672_data_from_before_and_a_refresh_that_worked_or_is_out_is_the_face(FetchStatus status)
        => Assert.Equal(MessageCase.Face, MessageRules.Of(status, held: true, list: true));

    [Fact]
    public void S18672_nothing_held_and_a_failed_load_is_the_problem_message_in_a_list()
    {
        Assert.Equal(MessageCase.Problem, MessageRules.Of(FetchStatus.Offline, held: false, list: true));
        Assert.Equal(MessageCase.Problem, MessageRules.Of(FetchStatus.Unreachable, held: false, list: true));
        Assert.Equal(StatusKind.Problem, MessageRules.Tone(MessageCase.Problem));
    }

    [Fact]
    public void S18672_a_list_empty_or_loading_is_the_quiet_message()
    {
        Assert.Equal(MessageCase.Quiet, MessageRules.Of(FetchStatus.Empty, held: false, list: true));
        Assert.Equal(MessageCase.Quiet, MessageRules.Of(FetchStatus.Loading, held: false, list: true));
        Assert.Equal(StatusKind.Empty, MessageRules.Tone(MessageCase.Quiet));
    }

    [Theory]
    [InlineData(FetchStatus.NotConfigured, true)]
    [InlineData(FetchStatus.NotConfigured, false)]
    [InlineData(FetchStatus.SignInRequired, false)]
    [InlineData(FetchStatus.Forbidden, false)]
    public void S18672_not_set_up_or_access_denied_with_nothing_held_is_the_set_up_message(FetchStatus status, bool held)
    {
        Assert.Equal(MessageCase.Setup, MessageRules.Of(status, held, list: true));
        Assert.Equal(StatusKind.Setup, MessageRules.Tone(MessageCase.Setup));
    }

    [Theory]
    [InlineData(FetchStatus.Loading)]
    [InlineData(FetchStatus.Offline)]
    [InlineData(FetchStatus.Empty)]
    [InlineData(FetchStatus.Ok)]
    public void S18673_a_face_that_is_no_list_keeps_its_face_while_loading_offline_or_without_data(FetchStatus status)
    {
        // Owner, 2026-12-10, WR-53: "Keep face with "--"".
        Assert.Equal(MessageCase.Face, MessageRules.Of(status, held: false, list: false));
    }

    [Fact]
    public void S18673_a_face_that_is_no_list_swaps_for_the_message_on_a_real_error()
        => Assert.Equal(MessageCase.Problem, MessageRules.Of(FetchStatus.Unreachable, held: false, list: false));

    [Fact]
    public void S18672_a_kit_screen_takes_the_case_its_kind_says()
    {
        KitScreen Screen(KitScreenKind kind, params string[] problems) => new(kind, "x", false, problems);
        Assert.Equal(MessageCase.Face, MessageRules.Of(Screen(KitScreenKind.Items)));
        Assert.Equal(MessageCase.Stale, MessageRules.Of(Screen(KitScreenKind.Items, "Work: No network")));
        Assert.Equal(MessageCase.Setup, MessageRules.Of(Screen(KitScreenKind.SignInRequired)));
        Assert.Equal(MessageCase.Setup, MessageRules.Of(Screen(KitScreenKind.NoAccounts)));
        Assert.Equal(MessageCase.Problem, MessageRules.Of(Screen(KitScreenKind.Problem)));
        Assert.Equal(MessageCase.Quiet, MessageRules.Of(Screen(KitScreenKind.Empty)));
        Assert.Equal(MessageCase.Quiet, MessageRules.Of(Screen(KitScreenKind.Loading)));
    }

    private static IEnumerable<DipRect> Drawn(MessageLay lay)
        => new[] { lay.Glyph, lay.Name, lay.Sentence, lay.Detail, lay.Action }.Where(b => b.Width > 0 && b.Height > 0);

    /// <summary>A body its title bar left no height once laid the message at scale 0, whose NaN boxes took the app down.</summary>
    [Theory]
    [InlineData(100, 0)]
    [InlineData(0, 60)]
    [InlineData(0, 0)]
    public void S22520_no_room_is_no_message_and_no_NaN(double width, double height)
    {
        var lay = MessageLayout.Lay(width, height, Failed);
        Assert.Equal((1.0, 0.0, 0.0), (lay.Scale, lay.GlyphSize, lay.Sentence.Width));
    }

    /// <summary>A card with room for the sentence on one line once broke it into three, for a scale it did not use.</summary>
    [Fact]
    public void S22525_a_sentence_with_room_for_one_line_keeps_it()
        => Assert.Equal((1, 1.0), MessageLayout.Lay(240, 120, Failed) is var lay ? (lay.SentenceLines, lay.Scale) : default);

    [Fact]
    public void S22521_only_a_trouble_has_a_mark()
    {
        Assert.Null(MessageRules.Mark(new ItemListState(StatusKind.Empty, "No habits yet")));
        Assert.Null(MessageRules.Mark(new ItemListState(StatusKind.Setup, "No list")));

        // Without a network it is a failure like any other where no word stands; a wait for the location keeps its own.
        Assert.Equal(MessageRules.Mark(new ItemListState(StatusKind.Problem, "Why.")), MessageRules.Mark(new ItemListState(StatusKind.Problem, "No network") { Picture = "own" }));
        Assert.Equal("own", MessageRules.Mark(new ItemListState(StatusKind.Empty, "Locating") { Picture = "own" }));
    }
}
