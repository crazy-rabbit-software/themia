using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21180]..[S-21188] A card that says one thing, box by box, with a measure of its own.</summary>
public sealed class AnswerPlanTests
{
    private static double Measure(AnswerText text, TypeStep step) => CardWalk.Measure(text, step);

    private static readonly AnswerSheet Full = new()
    {
        Name = ["Today"],
        Reading = [new AnswerText(new AnswerRun("13° 6°")).HoldingFor("13°", "-88°"), "13° 6°", "13°"],
        Answer = ["Light rain, 75%", "Rain, 75%", "Rain"],
        Line = ["Dry tomorrow to Sunday", "Dry from Fri"],
        Picture = true,
    };

    private static AnswerPlan Lay(double width, double height, AnswerSheet? sheet = null)
        => AnswerPlan.Lay(sheet ?? Full, new AnswerBox(width, height, CardWalk.Bar(width, height)), Measure);

    private static string Said(AnswerPlan plan) => string.Join(" / ", plan.Pieces.Select(p => p.Text?.Words ?? p.Part.ToString()));

    [Theory]
    [InlineData(20, 400, AnswerForm.Dot)]
    [InlineData(40, 20, AnswerForm.Line)]
    [InlineData(150, 55, AnswerForm.Line)]
    [InlineData(300, 55, AnswerForm.Strip)]
    [InlineData(60, 60, AnswerForm.Stack)]
    [InlineData(159, 300, AnswerForm.Stack)]
    [InlineData(160, 56, AnswerForm.Row)]
    public void S21181_the_box_alone_chooses_the_form(double width, double height, AnswerForm form) => Assert.Equal(form, AnswerPlan.FormOf(width, height));

    [Theory]
    [InlineData(20, 20, "Picture")]
    [InlineData(60, 20, "13° 6°")]
    [InlineData(110, 20, "Today / 13° 6°")]
    [InlineData(60, 60, "Picture / Today / 13° 6°")]
    [InlineData(110, 60, "Picture / Today / 13° 6°")]
    [InlineData(150, 100, "Picture / Today / 13° 6° / Light rain, 75% / Dry from Fri")]
    [InlineData(170, 60, "Picture / Light rain, 75% / Dry from Fri")]
    [InlineData(400, 60, "Picture / 13° 6° / Today / Light rain, 75% / Dry tomorrow to Sunday")]
    [InlineData(500, 30, "Picture / Light rain, 75% / Dry tomorrow to Sunday / 13° 6°")]
    public void S21181_a_box_says_what_it_has_room_for(double width, double height, string said) => Assert.Equal(said, Said(Lay(width, height)));

    [Fact]
    public void S21181_every_piece_stands_on_whole_DIPs_inside_the_card_and_over_no_other()
    {
        CardWalk.Check(Full);
        CardWalk.Check(AnswerSheet.Nothing(["Weather forecast", "Forecast"], ["No network", "Offline"]));
    }

    [Fact]
    public void S21181_a_box_that_grows_never_loses_a_part()
        => CardWalk.KeepsSaying(Full, ["Today"], ["13°"], ["ain"], ["Dry"]);

    [Theory]
    [InlineData(16, 16, 8)]
    [InlineData(20, 60, 12)]
    [InlineData(36, 36, 16)]
    public void S21181_a_picture_alone_keeps_the_inset_from_every_edge(double width, double height, double size)
    {
        var picture = Assert.Single(Lay(width, height).Pieces);
        Assert.Equal((AnswerPart.Picture, size, size), (picture.Part, picture.Width, picture.Height));
        Assert.True(picture.X >= FamilySpace.S1 && picture.Right <= width - FamilySpace.S1);
    }

    [Fact]
    public void S21180_no_text_is_smaller_than_the_legible_floor_but_in_a_card_lower_than_its_line()
    {
        foreach (var (width, height) in from w in Enumerable.Range(2, 60) from h in Enumerable.Range(2, 30) select (w * 10, h * 10))
        {
            Assert.All(Lay(width, height).Pieces.Where(p => p.Text is not null), p => Assert.True(p.Step.FontSize >= ScaleFloor.Text, $"{width}x{height}: '{p.Text}' at {p.Step.FontSize}"));
        }
    }

    [Fact]
    public void S21186_an_old_reading_is_marked_once_where_no_bar_says_it_and_its_reading_is_quiet()
    {
        var old = Full with { Stale = "From 8:12 AM" };
        foreach (var (width, height) in from w in Enumerable.Range(8, 60) from h in Enumerable.Range(2, 30) select (w * 10, h * 10))
        {
            var pieces = Lay(width, height, old).Pieces;
            Assert.Equal(CardWalk.Bar(width, height) > 0 ? 0 : 1, pieces.Count(p => p.Part == AnswerPart.Stale));
            Assert.DoesNotContain(pieces, p => p.Text?.Words.StartsWith("13°", StringComparison.Ordinal) == true && p.Role == ColourRole.TextPrimary);
        }

        Assert.Contains("From 8:12 AM", Said(Lay(400, 60, old)), StringComparison.Ordinal);
    }

    [Fact]
    public void S21187_nothing_held_says_what_the_card_is_about_and_why_and_nothing_else()
    {
        string[] said = ["Air quality", "Air", "No network", "Offline", "--"];
        var nothing = AnswerSheet.Nothing(["Air quality", "Air"], ["No network", "Offline"]);
        foreach (var (width, height) in from w in Enumerable.Range(2, 78) from h in Enumerable.Range(2, 78) select (w * 10, h * 10))
        {
            var words = Lay(width, height, nothing).Pieces.Select(p => p.Text?.Words ?? "?").ToList();
            var at = $"{width}x{height}: {string.Join(" / ", words)}";
            Assert.All(words, w => Assert.Contains(w, said));
            Assert.True(width < 100 || words.Any(w => w is "No network" or "Offline"), at);
            Assert.True(width < 80 || CardWalk.Bar(width, height) > 0 || words.Any(w => w.StartsWith("Air", StringComparison.Ordinal)), at);
            Assert.True(width < 80 || CardWalk.Bar(width, height) > 0 == words.Contains("--"), at);
        }
    }

    [Fact]
    public void S21182_a_text_holds_its_room_for_what_could_stand_in_a_part_of_it()
    {
        var text = new AnswerText(new AnswerRun("Rain on "), new AnswerRun("Friday", ColourRole.TextPrimary), new AnswerRun(", 8°")).HoldingFor("Friday", "Wednesday", "Sunday").HoldingFor("8°", "-88°").HoldingFor("Monday", "Tuesday");
        Assert.Equal(["Rain on Wednesday, 8°", "Rain on Sunday, 8°", "Rain on Friday, -88°", "Rain on Wednesday, -88°", "Rain on Sunday, -88°"], text.Held.Select(h => h.Words));
        Assert.Equal("Rain on Friday, 8°", text.Words);
        Assert.Equal(Math.Ceiling(Measure("Rain on Wednesday, -88°", AnswerType.Caption)), AnswerType.Room(text, AnswerType.Caption, Measure));

        var wide = Math.Ceiling(Measure("Rain on Wednesday, -88°", AnswerType.Caption));
        Assert.Null(AnswerType.Fit([text], wide - 1, [AnswerType.Caption], Measure));
        Assert.Equal(Math.Ceiling(Measure(text, AnswerType.Caption)), AnswerType.Fit([text], wide, [AnswerType.Caption], Measure)?.Width);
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
