using Themia.App.Services.Web;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.VideoStream.Tests;

/// <summary>[S-21345] Where the picture and its words stand, in every box.</summary>
public sealed class StreamArrangementTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 42, 7);

    private const string Name = "Video stream";

    /// <summary>About the width of a text as the card measures it.</summary>
    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * 0.5);

    private sealed record Drawn(bool Bar, bool Button, bool BarSays, StreamFace Face, IReadOnlyList<string> Words, StreamButton Asked)
    {
        /// <summary>Which of the state's words stand, in the bar or on the plate; -1: none.</summary>
        public int Rung => BarSays ? 0 : Face.Said;

        /// <summary>Resume or Retry in sight, in the bar or at the plate's end.</summary>
        public bool InSight => Button || Face.Button.Width > 0;

        public IReadOnlyList<StreamButton> Over(StreamState state) => StreamArrangement.Over(Face, StreamWords.Over(state), Asked, Button);
    }

    /// <summary>A card with a picture as the view draws it: what its bar says, and its panel's face.</summary>
    private static Drawn Card(double width, double height, StreamState state, double minutes, string name, bool hidden = false)
    {
        var age = TimeSpan.FromMinutes(minutes);
        var words = StreamWords.Of(Locale.En, state, age, Now, 0);
        var held = Wide(StreamWords.Held(Locale.En, state, age, Now, 0), FamilyType.Caption);
        var mark = state == StreamState.Live ? FamilySpace.S2 : FamilyShape.Icon;
        var bar = !hidden && width >= StreamArrangement.BarWide && height >= StreamArrangement.BarFrom;
        var title = Wide(name, FamilyType.BodyStrong);
        var says = bar && StreamArrangement.BarSays(width, title, mark, held);
        var asked = StreamWords.Button(state, addressValid: true);
        var button = bar && asked != StreamButton.None && StreamArrangement.BarHasButton(width, title);
        var face = StreamArrangement.For(width, height - (bar ? HeadLayout.NaturalBand : 0), new StreamSay(
            bar || hidden ? 0 : title,
            bar || hidden ? 0 : Wide(name, FamilyType.Caption),
            mark,
            StreamWords.Least(Locale.En).Max(w => Wide(w, FamilyType.Caption)),
            held,
            says ? [] : [.. words.Select(w => Wide(w, FamilyType.Caption))],
            bar,
            !button,
            asked is StreamButton.Play or StreamButton.Refresh && !button));
        return new Drawn(bar, button, says, face, words, asked);
    }

    [Fact]
    public void S21345_a_new_card_is_300_by_200_with_its_bar_and_the_bar_less_without()
    {
        var config = new VideoStreamConfig();
        Assert.Equal(new SizeDip(300, 200), StreamArrangement.Sizing(config).Natural);
        config.Head.Place = HeadPlace.Hidden;
        Assert.Equal(new SizeDip(300, 170), StreamArrangement.Sizing(config).Natural);

        // Its bar says "Live" and has the button; the picture is clean.
        var card = Card(300, 200, StreamState.Live, 0, Name);
        Assert.True(card is { BarSays: true, Button: true, Face.Plate.Width: 0 });
        Assert.Equal(new GraphBox(0, 0, 300, 170), card.Face.Picture);
    }

    /// <summary>The five boxes and the states of the review, and every other: the bar, the plate or the glyph says the state, and a larger card says no less of it.</summary>
    [Theory]
    [InlineData(StreamState.Live)]
    [InlineData(StreamState.Paused)]
    [InlineData(StreamState.Dropped)]
    [InlineData(StreamState.Refused)]
    public void S21345_a_larger_card_never_says_less_of_the_state_nor_loses_the_name(StreamState state)
    {
        foreach (var hidden in new[] { false, true })
        {
            foreach (var name in new[] { Name, "Front door", "Garden and back entrance camera" })
            {
                foreach (var minutes in new[] { 4, 12, 75 })
                {
                    BoxWalk.Contain($"{state}, {name}, {minutes} min, hidden {hidden}", (width, height) =>
                    {
                        var card = Card(width, height, state, minutes, name, hidden);
                        var said = card.Rung;
                        List<string> facts = [];
                        if (said >= 0 || card.Face.Glyph.Width > 0)
                        {
                            facts.Add("the state's mark");
                        }

                        Assert.True(facts.Count > 0, $"{state} {width}x{height} says nothing");
                        for (var i = said; i >= 0 && i < card.Words.Count; i++)
                        {
                            facts.Add($"wording {i}");
                        }

                        if (card.Bar || card.Face.Named)
                        {
                            facts.Add("the name");
                        }

                        if (card.Bar || card.Face.Large)
                        {
                            facts.Add("the name at 14");
                        }

                        if (state != StreamState.Live && card.InSight)
                        {
                            facts.Add("the button");
                        }

                        return facts;
                    });
                }
            }
        }
    }

    /// <summary>The box alone says whether the name stands and at which type: every state shows it as the live one does.</summary>
    [Fact]
    public void S21345_no_state_takes_the_name_away_and_longer_words_wait_for_it()
    {
        foreach (var name in new[] { Name, "Front door", "Garden and back entrance camera" })
        {
            for (var width = 20; width <= 800; width += 2)
            {
                foreach (var height in new[] { 20, 24, 50, 60, 90, 99 })
                {
                    var live = Card(width, height, StreamState.Live, 0, name).Face;
                    foreach (var state in Enum.GetValues<StreamState>())
                    {
                        foreach (var minutes in new[] { 0.5, 4, 59, 75 })
                        {
                            var face = Card(width, height, state, minutes, name).Face;
                            Assert.True((face.Named, face.Large) == (live.Named, live.Large), $"{state} {minutes} min {name} {width}x{height}: {face}");
                            Assert.False(state is StreamState.Paused or StreamState.Dropped && face.Said == 0 && !face.Named, $"{state} {width}x{height}: the longest words without the name");
                        }
                    }
                }
            }
        }

        // The name and what can be done about the state stand together.
        foreach (var state in new[] { StreamState.Paused, StreamState.Dropped })
        {
            Assert.True(Card(230, 90, state, 4, Name) is { Face.Named: true, InSight: true });
        }
    }

    /// <summary>Resume and Retry never go behind the pointer again once a box has them in sight.</summary>
    [Fact]
    public void S21345_the_states_button_stays_in_sight_from_the_line_to_the_bar()
    {
        foreach (var state in new[] { StreamState.Paused, StreamState.Dropped, StreamState.Refused })
        {
            foreach (var hidden in new[] { false, true })
            {
                for (var width = 130; width <= 800; width += 10)
                {
                    for (var height = 24; height <= 300; height += 4)
                    {
                        var card = Card(width, height, state, 4, Name, hidden);
                        Assert.True(card.InSight, $"{state} {width}x{height} hidden {hidden}");
                        Assert.False(card.Button && card.Face.Button.Width > 0, $"{state} {width}x{height}: twice");
                    }
                }
            }
        }

        Assert.False(Card(300, 90, StreamState.Live, 0, Name).InSight);
    }

    /// <summary>One path: a button in the title bar or on the plate is not over the picture as well, and none there stands on the plate's own.</summary>
    [Fact]
    public void S21345_the_buttons_under_the_pointer_are_never_one_that_is_in_sight()
    {
        foreach (var state in Enum.GetValues<StreamState>())
        {
            foreach (var hidden in new[] { false, true })
            {
                for (var width = 30; width <= 800; width += 10)
                {
                    foreach (var height in new[] { 60, 90, 100, 130, 200, 400 })
                    {
                        var card = Card(width, height, state, 4, Name, hidden);
                        var over = card.Over(state);
                        Assert.False(card.InSight && over.Contains(card.Asked), $"{state} {width}x{height}: {card.Asked} twice");
                        Assert.False(card.Face.Button.Width > 0 && over.Count > 0 && StreamArrangement.Meets(card.Face, over.Count), $"{state} {width}x{height}: on the plate's button");
                    }
                }
            }
        }

        Assert.Equal([StreamButton.Rotate, StreamButton.Refresh], Card(300, 200, StreamState.Live, 0, Name).Over(StreamState.Live));
        Assert.Equal([StreamButton.Pause, StreamButton.Rotate], Card(300, 200, StreamState.Dropped, 4, Name).Over(StreamState.Dropped));
        Assert.Equal([StreamButton.Pause, StreamButton.Rotate, StreamButton.Refresh], Card(300, 60, StreamState.Live, 0, Name).Over(StreamState.Live));
    }

    [Fact]
    public void S21345_a_card_under_60_high_has_no_picture_and_every_other_is_covered_by_it()
    {
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                foreach (var state in new[] { StreamState.Live, StreamState.Paused, StreamState.Dropped, StreamState.Refused })
                {
                    foreach (var hidden in new[] { false, true })
                    {
                        var picture = Card(width, height, state, 4, Name, hidden).Face.Picture;
                        var bar = !hidden && width >= 100 && height >= 100 ? HeadLayout.NaturalBand : 0;
                        Assert.Equal(height < 60 ? default : new GraphBox(0, 0, width, height - bar), picture);
                    }
                }
            }
        }
    }

    [Fact]
    public void S21345_a_line_says_the_name_and_the_state_and_ends_in_its_button_where_both_stand_whole()
    {
        for (var height = 20; height < 60; height++)
        {
            Assert.True(Card(600, height, StreamState.Live, 0, Name).Face is { Named: true, Said: 0 });
            var dropped = Card(600, height, StreamState.Dropped, 4, Name).Face;
            Assert.True(dropped is { Named: true, Said: 0 } && dropped.Button.Width > 0 == height >= 24, $"{height}");
        }

        for (var width = 20; width <= 800; width++)
        {
            var face = Card(width, 40, StreamState.Dropped, 4, Name).Face;
            Assert.True(face.Button.Width <= 0 || (face.Said >= 0 && face.Plate.X + face.Plate.Width <= face.Button.X), $"{width}");
        }
    }

    [Fact]
    public void S21345_every_part_stands_in_the_picture_in_whole_dips()
    {
        foreach (var state in Enum.GetValues<StreamState>())
        {
            for (var width = 1; width <= 800; width += width < 120 ? 1 : 13)
            {
                for (var height = 1; height <= 300; height += height < 110 ? 3 : 23)
                {
                    var card = Card(width, height, state, 4, Name);
                    var (face, down) = (card.Face, height - (card.Bar ? HeadLayout.NaturalBand : 0));
                    foreach (var box in new[] { face.Plate, face.Glyph, face.Button }.Where(b => b.Width > 0))
                    {
                        Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= down, $"{state} {width}x{height}: {box}");
                        Assert.True(box.X == Math.Floor(box.X) && box.Width == Math.Floor(box.Width) && box.Y == Math.Floor(box.Y), $"{state} {width}x{height}: {box}");
                    }

                    Assert.False(face.Plate.Width > 0 && face.Glyph.Width > 0);
                }
            }
        }
    }

    /// <summary>The bar holds its state and its button only beside the whole name, so neither ever shrinks the name's type or cuts it.</summary>
    [Fact]
    public void S21346_nothing_in_the_bar_costs_the_name_and_an_age_does_not_move_the_state()
    {
        for (var width = 100; width <= 800; width += 10)
        {
            foreach (var name in new[] { Name, "Front door", "Garden and back entrance camera" })
            {
                foreach (var state in new[] { StreamState.Live, StreamState.Paused, StreamState.Dropped, StreamState.Refused })
                {
                    var card = Card(width, 200, state, 4, name);
                    var parts = (card.Button ? HeadLayout.PartGap + FamilyShape.LineButton : 0)
                        + (card.BarSays ? HeadLayout.PartGap + 16 + FamilySpace.S2 + Wide(card.Words[0], FamilyType.Caption) : 0);
                    Assert.True(parts == 0 || Wide(name, FamilyType.BodyStrong) + parts <= FamilySpace.Within(width), $"{state} {width}: {name}");
                    Assert.Equal(card.Button, Card(width, 200, StreamState.Live, 0, name).Button);
                    Assert.Equal(card.BarSays, Card(width, 200, state, 12, name).BarSays);
                }
            }
        }
    }
}
