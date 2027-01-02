using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.Readings;
using Themia.Sdk.Timers;
using Xunit;

namespace Themia.Tests;

/// <summary>[S-25021] What keeps a widget from fading: a level that warns, something that rings or waits for an answer.</summary>
public class AttentionTests
{
    [Theory]
    [InlineData(ColourRole.TextPrimary, false)]
    [InlineData(ColourRole.Caution, true)]
    [InlineData(ColourRole.Critical, true)]
    [InlineData(ColourRole.Gain, false)]
    public void S25021_a_level_that_warns_asks(ColourRole role, bool asks)
    {
        var facts = new MeterFacts("Memory", new MeterWord("91", "%")) { Role = role };
        Assert.Equal(asks, Attention.Asks(facts));
        Assert.False(Attention.Asks(facts with { Bare = true }));
        Assert.Equal(asks, Attention.Asks(new ListFace { Reading = new ListReading("Pen", "9 %", "9") { LevelRole = role } }));
        Assert.Equal(asks, Attention.Asks(new TimeShown { Names = ["Alarm"], Role = role }));
    }

    [Fact]
    public void S25021_a_price_that_falls_warns_of_nothing_and_an_answer_awaited_asks()
    {
        Assert.False(Attention.Asks(new MeterFacts("AMD", new MeterWord("160", "")) { Change = new MeterChange("-1 %", "-8 %", ColourRole.Critical) }));
        Assert.False(Attention.Asks(new ListFace()));
        Assert.True(Attention.Asks(new TimeShown { Names = ["Focus"], Answers = [new TimeAction("x", "Dismiss", () => { })] }));
    }
}
