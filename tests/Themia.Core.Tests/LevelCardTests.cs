using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21007] The level's card by itself: its name, its figure and the muted word over every box and every state.</summary>
public sealed class LevelCardTests
{
    private static readonly LevelState[] States = Enum.GetValues<LevelState>();

    private static readonly (string Name, string Short, string Muted)[] Kinds =
        [("Brightness", "Screen", ""), ("Volume", "Sound", "Muted"), ("Lautstärke", "Ton", "Stumm"), ("Volumen del sonido", "Sonido", "Silenciado")];

    private static LevelSaid Said((string Name, string Short, string Muted) kind, LevelState state, int percent = 62)
        => new(kind.Name, kind.Short, state, percent, percent + "%", "100%") { MutedWord = kind.Muted, Button = kind.Muted.Length > 0 };

    private static LevelPart Card(double width, double height, LevelSaid said, bool bare = false)
        => LevelCard.First(LevelCard.Form(width, height, said, PlacedParts.Wide, bare), width, height, said, PlacedParts.Wide, bare);

    /// <summary>0: the card says no name; 1: the short one; 2: the whole one.</summary>
    private static int Named(LevelPart card) => card.Texts.Any(t => t.Says.Text == card.Of.Name) ? 2 : card.Texts.Any(t => t.Says.Text == card.Of.Short) ? 1 : 0;

    private static IEnumerable<LevelState> Of((string Name, string Short, string Muted) kind) => States.Where(s => s != LevelState.Muted || kind.Muted.Length > 0);

    [Fact]
    public void S21007_the_box_alone_picks_the_names_wording_never_the_level_or_its_state()
    {
        foreach (var kind in Kinds)
        {
            foreach (var (width, height) in Walk())
            {
                foreach (var bare in new[] { false, true })
                {
                    var rungs = Of(kind).SelectMany(s => new[] { 0, 7, 62, 100 }.Select(p => Named(Card(width, height, Said(kind, s, p), bare)))).Distinct().ToList();
                    Assert.True(rungs.Count == 1, $"{kind.Name} in {width}x{height}, bare {bare}: {string.Join(", ", rungs)}");
                }
            }
        }
    }

    [Fact]
    public void S21007_a_larger_box_never_says_a_shorter_name()
    {
        foreach (var kind in Kinds)
        {
            foreach (var state in Of(kind))
            {
                var said = Said(kind, state);
                foreach (var bare in new[] { false, true })
                {
                    for (var width = 20.0; width <= 400; width += 10)
                    {
                        for (var height = 20.0; height <= 400; height += 10)
                        {
                            var here = Named(Card(width, height, said, bare));
                            Assert.True(Named(Card(width + 10, height, said, bare)) >= here, $"{kind.Name}, {state}, bare {bare}: {width + 10}x{height} says less than {width}x{height}");
                            Assert.True(Named(Card(width, height + 10, said, bare)) >= here, $"{kind.Name}, {state}, bare {bare}: {width}x{height + 10} says less than {width}x{height}");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S21007_no_text_is_cut_and_a_muted_word_once_said_stays_said()
    {
        foreach (var kind in Kinds)
        {
            foreach (var state in Of(kind))
            {
                foreach (var bare in new[] { false, true })
                {
                    foreach (var (width, height) in Walk())
                    {
                        var card = Card(width, height, Said(kind, state, 100), bare);
                        Assert.All(card.Texts, t => Assert.True(PlacedParts.Wide(t.Says.Text, t.Step) <= t.Box.Width, $"{kind.Name}, {state}, {width}x{height}: {t.Says.Text} is cut"));
                        Assert.All(card.Texts.Where(t => t.Across == TextSide.Centre), t => Assert.True(PlacedParts.Wide(t.Says.Text, t.Step) <= width - 4, $"{kind.Name}, {state}, {width}x{height}: {t.Says.Text} is at the edge"));
                        PlacedParts.Hold(new LevelPlan([card], [], []), width, height);
                        if (state == LevelState.Muted)
                        {
                            Assert.True(Muted(card) != card.Glyph.Width > 0, $"{kind.Name}, {width}x{height}: the word or the crossed speaker");
                            Assert.True(!Muted(card) || (Muted(Card(width + 10, height, card.Of, bare)) && Muted(Card(width, height + 10, card.Of, bare))), $"{kind.Name}, bare {bare}: a box over {width}x{height} loses the word");
                        }
                    }
                }
            }
        }

        static bool Muted(LevelPart card) => card.Texts.Any(t => t.Says.Text == card.Of.MutedWord);
    }

    [Theory]
    [InlineData(40, 60)]
    [InlineData(40, 100)]
    [InlineData(110, 60)]
    [InlineData(100, 60)]
    public void S21007_muted_the_word_stands_whole(double width, double height)
        => Assert.Contains(Card(width, height, Said(Kinds[1], LevelState.Muted)).Texts, t => t.Says.Text == "Muted");

    [Fact]
    public void S21007_the_unit_never_leaves_a_wider_card()
    {
        foreach (var height in new[] { 20.0, 30, 60, 100 })
        {
            var unit = false;
            for (var width = 20.0; width <= 400; width += 10)
            {
                var has = Card(width, height, Said(Kinds[1], LevelState.Set)).Texts.Any(t => t.Says.Text == "62%");
                Assert.True(has || !unit, $"{width}x{height}");
                unit |= has;
            }
        }
    }

    [Fact]
    public void S21007_a_form_stands_by_its_lines_height_not_by_the_box_it_was_drawn_for()
    {
        // 60 high at a scale of 1.05: the line keeps its place, an inset less over and under it.
        Assert.Equal((CardForm.Head, CardForm.Line, CardForm.Head), (LevelCard.Shape(300, 57), LevelCard.Shape(300, 50), LevelCard.Shape(300, 60)));
        var (low, line) = (Card(300, 57, Said(Kinds[1], LevelState.Set)), Card(300, 60, Said(Kinds[1], LevelState.Set)));
        Assert.Equal((line.Rail.Y - 2, line.Rail.Width), (low.Rail.Y, low.Rail.Width));

        // The name over the figure in a card too low for the bar under them.
        Assert.Equal(["Volume", "62%"], Card(60, 40, Said(Kinds[1], LevelState.Set)).Texts.Select(t => t.Says.Text));
        Assert.Equal((0.0, true), (Card(60, 50, Said(Kinds[1], LevelState.Set)).Rail.Width, Card(57, 57, Said(Kinds[1], LevelState.Set)).Rail.Width > 0));
    }

    private static IEnumerable<(double Width, double Height)> Walk()
        => from w in Enumerable.Range(2, 39) from h in new[] { 20.0, 30, 40, 50, 57, 60, 90, 100, 200 } select (w * 10.0, h);
}
