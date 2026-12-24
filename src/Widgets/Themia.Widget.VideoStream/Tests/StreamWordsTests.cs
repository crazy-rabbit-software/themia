using Themia.App.Services.Web;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.VideoStream.Tests;

/// <summary>[S-21346] What the card says of its stream, and that it never says its address.</summary>
public sealed class StreamWordsTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 42, 7);

    private static IReadOnlyList<string> Say(StreamState state, TimeSpan? age, int every = 0) => StreamWords.Of(Locale.En, state, age, Now, every);

    [Theory]
    [InlineData(false, false, StreamPhase.Live, StreamState.Refused, StreamMark.Warning, StreamButton.None)]
    [InlineData(true, true, StreamPhase.Live, StreamState.Paused, StreamMark.Pause, StreamButton.Play)]
    [InlineData(true, false, StreamPhase.Live, StreamState.Live, StreamMark.Dot, StreamButton.Pause)]
    [InlineData(true, false, StreamPhase.Connecting, StreamState.Connecting, StreamMark.Waiting, StreamButton.None)]
    [InlineData(true, false, StreamPhase.Retrying, StreamState.Dropped, StreamMark.Warning, StreamButton.Refresh)]
    [InlineData(true, false, StreamPhase.Unsupported, StreamState.Refused, StreamMark.Warning, StreamButton.Refresh)]
    public void S21346_each_state_has_its_mark_and_its_button(bool valid, bool paused, StreamPhase phase, StreamState state, StreamMark mark, StreamButton button)
    {
        Assert.Equal(state, StreamWords.State(valid, paused, phase));
        Assert.Equal((mark, button), (StreamWords.Mark(state), StreamWords.Button(state, valid)));
    }

    [Fact]
    public void S21346_live_is_said_of_an_open_stream_alone()
    {
        Assert.Equal(["Live"], Say(StreamState.Live, TimeSpan.FromSeconds(3)));
        Assert.Equal(["40 s ago", "40s"], Say(StreamState.Live, TimeSpan.FromSeconds(40), every: 60));
    }

    [Fact]
    public void S21346_a_dropped_stream_says_how_long_the_longest_first()
    {
        var words = Say(StreamState.Dropped, TimeSpan.FromSeconds(250));
        Assert.Equal(["No picture for 4m", "No picture", "4m"], words);
        Assert.Equal(["Reconnecting"], Say(StreamState.Dropped, null));
        Assert.Contains(Formatting.Duration(Locale.De, TimeSpan.FromSeconds(250), 1), StreamWords.Of(Locale.De, StreamState.Dropped, TimeSpan.FromSeconds(250), Now, 0));
    }

    /// <summary>No state's shortest words need more than the room the name's place is held for.</summary>
    [Fact]
    public void S21345_every_state_over_a_picture_has_words_as_short_as_the_least()
    {
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            var least = StreamWords.Least(locale).Max(w => w.Length);
            foreach (var state in Enum.GetValues<StreamState>())
            {
                foreach (var minutes in new[] { 0.5, 4, 59, 75, 3000 })
                {
                    Assert.True(StreamWords.Of(locale, state, TimeSpan.FromMinutes(minutes), Now, 60)[^1].Length <= least, $"{locale} {state} {minutes}");
                }
            }
        }
    }

    [Fact]
    public void S21346_a_paused_stream_says_when_in_the_locales_clock_and_never_of_another_day()
    {
        var words = Say(StreamState.Paused, TimeSpan.FromMinutes(4));
        Assert.Equal("Paused at " + LocaleFormat.Time(Locale.En, Now.AddMinutes(-4)), words[0]);
        Assert.Equal(["Paused"], Say(StreamState.Paused, TimeSpan.FromDays(2)));
        Assert.Equal(["Paused"], Say(StreamState.Paused, null));
    }

    [Theory]
    [InlineData(0.4, "now")]
    [InlineData(4.9, "4 s ago")]
    [InlineData(59, "59 s ago")]
    [InlineData(150, "2 min. ago")]
    [InlineData(7300, "2 hr. ago")]
    public void S21346_the_age_reads_in_seconds_then_minutes_then_hours(double seconds, string expected)
        => Assert.Equal(expected, StreamWords.Age(Locale.En, TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData("camera.local refused the connection")]
    [InlineData("no answer from 192.168.1.50:8080")]
    [InlineData("http://user:secret@cam/stream")]
    [InlineData("frontdoor was refused")]
    [InlineData("The nursery did not answer")]
    [InlineData("cam:8080 is not allowed")]
    [InlineData("")]
    [InlineData(null)]
    public void S21346_a_reason_that_holds_an_address_is_never_said(string? detail)
        => Assert.Equal(VideoStreamStr.VideoStream_Refused.Text(Locale.En), StreamWords.Refusal(Locale.En, detail, "nursery"));

    [Fact]
    public void S21346_any_other_reason_stands_as_the_connection_said_it()
        => Assert.Equal("The camera answered 401 Unauthorized.", StreamWords.Refusal(Locale.En, "The camera answered 401 Unauthorized."));

    [Fact]
    public void S21348_a_stream_without_a_picture_says_why_the_longest_first()
    {
        Assert.Equal(["Reconnecting", "No stream"], StreamWords.Why(Locale.En, StreamState.Dropped, picture: false));
        Assert.Equal(["Stream refused the connection", "Refused"], StreamWords.Why(Locale.En, StreamState.Refused, picture: false, detail: "cam:8080 is not allowed"));
        Assert.Equal(["The camera answered 401 Unauthorized.", "Stream unavailable", "No stream"], StreamWords.Why(Locale.En, StreamState.Refused, picture: false, detail: "The camera answered 401 Unauthorized."));
        Assert.Equal(["Only http and https streams", "Not set up"], StreamWords.Why(Locale.En, StreamState.Refused, picture: false, problem: "Only http and https streams"));
    }

    [Fact]
    public void S21348_a_picture_stands_instead_and_no_message_ends_in_a_stop()
    {
        Assert.All(Enum.GetValues<StreamState>(), s => Assert.Empty(StreamWords.Why(Locale.En, s, picture: true)));
        Assert.Equal(["Paused"], StreamWords.Why(Locale.En, StreamState.Paused, picture: false));
        Assert.Equal(["Connecting"], StreamWords.Why(Locale.En, StreamState.Connecting, picture: false));
        foreach (var state in Enum.GetValues<StreamState>())
        {
            Assert.All(StreamWords.Why(Locale.De, state, picture: false), w => Assert.False(w[^1] is '.' or '…', w));
        }
    }

    /// <summary>Under the bar or in the whole card, every box says a reason in words, from 60 wide and 20 high on.</summary>
    [Theory]
    [InlineData(StreamState.Dropped)]
    [InlineData(StreamState.Refused)]
    [InlineData(StreamState.Paused)]
    [InlineData(StreamState.Connecting)]
    public void S21348_every_card_says_why_and_a_larger_one_never_less(StreamState state)
    {
        MessageText Text(string text, double size) => new(Math.Ceiling(text.Length * size * 0.5), [.. text.Split(' ').Select(w => Math.Ceiling(w.Length * size * 0.5))], size * 0.3);
        var said = StreamWords.Why(Locale.En, state, picture: false);
        var measure = new MessageMeasure([.. said.Select(w => new MessageWords(Text(w, FamilyType.BodySize), Text(w, FamilyType.CaptionSize)))], 0, [new MessageLabel(59, 47)], ActionGlyph: true);
        var item = new HeadItem(StreamArrangement.BarWide, StreamArrangement.BarFrom - HeadLayout.NaturalBand, Own: true);
        BoxWalk.Contain($"{state}", (width, height) =>
        {
            var bar = HeadForms.Fit(width, height, HeadLayout.NaturalBand, 90, item) == HeadForm.Bar;
            var lay = MessageLayout.Lay(width, bar ? height - HeadLayout.NaturalBand : height, measure);
            Assert.True(lay.Sentence.Width > 0 || width < 60, $"{state} {width}x{height} says no reason");

            // A bar takes its band from the message: the reason in some wording stands on both sides of that step.
            return lay.Sentence.Width > 0 ? ["why"] : [];
        });
    }

    [Fact]
    public void S1313_an_age_is_said_each_second_for_a_minute_then_four_times_a_minute()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), StreamWords.Tick(TimeSpan.FromSeconds(59)));
        Assert.Equal(TimeSpan.FromSeconds(15), StreamWords.Tick(TimeSpan.FromSeconds(60)));
    }

    [Fact]
    public void S473_set_up_asks_for_a_stream()
        => Assert.Equal(VideoStreamStr.VideoStream_Setup.Text(), ((ISetupRule)new VideoStreamConfig()).SetupSentence);
}
