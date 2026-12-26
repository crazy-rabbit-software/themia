using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21182]..[S-21188] What the weather widgets' frame says and where its message stands.</summary>
public sealed class AnswerFrameTests
{
    [Fact]
    public void S21182_the_longest_wording_on_the_largest_step_that_holds_one()
    {
        static double Measure(AnswerText text, TypeStep step) => text.Words.Length * step.FontSize;
        IReadOnlyList<TypeStep> steps = [AnswerType.Strong, AnswerType.Caption];
        IReadOnlyList<AnswerText> said = ["No network", "Offline"];
        Assert.Equal(("No network", 140.0), Of(140));
        Assert.Equal(("Offline", 98.0), Of(139));
        Assert.Equal(("Offline", 84.0), Of(90));
        Assert.Null(AnswerType.Fit(said, 83, steps, Measure));

        (string, double)? Of(double room) => AnswerType.Fit(said, room, steps, Measure) is { } fits ? (fits.Text.Words, fits.Width) : null;
    }

    [Fact]
    public void S21186_an_old_reading_names_its_time_by_the_language()
        => Assert.StartsWith("From 8:12", AnswerSay.From(Locale.En, new TimeOnly(8, 12)), StringComparison.Ordinal);

    [Theory]
    [InlineData(300, 60, HeadPlace.Hidden)]
    [InlineData(300, 160, HeadPlace.Hidden)]
    [InlineData(300, 160, HeadPlace.Top)]
    public void S21188_the_message_stands_in_the_middle_of_its_body(double width, double height, HeadPlace place)
    {
        var body = HeadLayout.Body(new WidgetArea(width, height), place: place);
        var top = HeadLayout.MessageTop(lifted: false);
        Assert.Equal(body.Height / 2, top + ((body.Height - top) / 2));
        Assert.Equal(FamilySpace.Inset, HeadLayout.MessageTop(lifted: true));
    }
}
