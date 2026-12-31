using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24851] Windows asks Themia to go for an update or its removal: heard whenever it asks, answered once.</summary>
public sealed class ClosingAskedTests
{
    [Fact]
    public void S24851_a_question_put_while_themia_starts_is_answered_once_someone_can()
    {
        var asked = new ClosingAsked();
        var left = 0;

        asked.Ask();
        Assert.True(asked.Asked);
        asked.AnswerWith(() => left++);

        Assert.Equal(1, left);
    }

    [Fact]
    public void S24851_a_question_to_every_window_is_answered_once()
    {
        var asked = new ClosingAsked();
        var left = 0;
        asked.AnswerWith(() => left++);
        Assert.False(asked.Asked);
        Assert.Equal(0, left);

        asked.Ask();
        asked.Ask();
        asked.Ask();

        Assert.Equal(1, left);
    }

    [Theory]
    [InlineData(0x0016u, 1, 0x1L, true)] // as Windows sends it for an update or a removal
    [InlineData(0x0016u, 1, 0x40000001L, true)] // forced (ENDSESSION_CRITICAL)
    [InlineData(0x0016u, 0, 0x1L, false)] // called off: a program refused
    [InlineData(0x0016u, 1, 0x0L, false)] // the PC shuts down
    [InlineData(0x0016u, 1, 0x80000000L, false)] // the user signs out
    [InlineData(0x0011u, 0, 0x1L, false)] // only asked whether it could
    [InlineData(0x0010u, 0, 0x1L, false)] // a plain close: the desktop stays ([S-23742])
    public void S24851_only_the_end_of_this_app_is_the_question(uint message, int wParam, long lParam, bool expected)
        => Assert.Equal(expected, ClosingAsked.IsAsked(message, wParam, (nint)lParam));
}
