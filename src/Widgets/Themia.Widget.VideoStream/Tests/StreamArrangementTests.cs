using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.VideoStream.Tests;

/// <summary>[S-21345] [S-21346] The stream's size and what its title bar has room for.</summary>
public sealed class StreamArrangementTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 42, 7);

    /// <summary>About the width of a text as the card measures it.</summary>
    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * 0.5);

    [Fact]
    public void S21345_a_new_card_is_300_by_200_with_its_bar_and_the_bar_less_without()
    {
        Assert.Equal(new SizeDip(300, 200), StreamArrangement.Sizing(new VideoStreamConfig()).Natural);
        Assert.Equal(200 - HeadLayout.NaturalBand, StreamArrangement.Sizing(new VideoStreamConfig { Head = new HeadConfig { Place = HeadPlace.Hidden } }).Natural.Height);
    }

    [Theory]
    [InlineData("Video stream")]
    [InlineData("Front door")]
    public void S21346_nothing_in_the_bar_costs_the_name_and_a_wider_bar_never_says_less(string name)
    {
        var title = Wide(name, FamilyType.BodyStrong);
        foreach (var state in Enum.GetValues<StreamState>())
        {
            var held = Wide(StreamWords.Held(Locale.En, state, TimeSpan.FromMinutes(4), Now, 0), FamilyType.Caption);
            var before = 0;
            for (var width = StreamArrangement.BarWide; width <= 800; width += 10)
            {
                var button = StreamArrangement.BarHasButton(width, title);
                var marks = StreamArrangement.BarSays(width, title, FamilyShape.Icon, 0);
                var says = StreamArrangement.BarSays(width, title, FamilyShape.Icon, held);
                Assert.True((!says || marks) && (!marks || button), $"{state} {width}");
                if (says)
                {
                    Assert.True(title + FamilyShape.Icon + held + FamilyShape.LineButton <= FamilySpace.Within(width), $"{state} {width}");
                }

                var now = (button ? 1 : 0) + (marks ? 1 : 0) + (says ? 1 : 0);
                Assert.True(now >= before, $"{state} {width}");
                before = now;
            }

            Assert.Equal(3, before);
        }
    }

    [Fact]
    public void S21346_an_age_that_grows_does_not_move_the_state()
        => Assert.Single(new[] { 1, 9, 10, 59 }.Select(m => StreamWords.Held(Locale.En, StreamState.Dropped, TimeSpan.FromMinutes(m), Now, 0)).Distinct());

    [Fact]
    public void S21346_rolled_up_the_longest_words_that_fit_stand()
    {
        Assert.Equal(0, StreamArrangement.Longest([90, 50, 20], 90));
        Assert.Equal(1, StreamArrangement.Longest([90, 50, 20], 60));
        Assert.Equal(-1, StreamArrangement.Longest([90, 50, 20], 10));
    }
}
