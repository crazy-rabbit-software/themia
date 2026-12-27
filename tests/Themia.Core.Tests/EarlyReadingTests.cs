using Themia.Core.SystemData;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24691] What is read off the UI thread is there when the tick draws.</summary>
public sealed class EarlyReadingTests
{
    private readonly EarlyReading<int> _reading = new();

    [Fact]
    public void S24691_an_answer_before_the_tick_waits_for_it_and_is_taken_once()
    {
        _reading.Begin(early: true);
        Assert.True(_reading.Keep(7, now: 100));

        Assert.True(_reading.Take(150, out var value));
        Assert.Equal(7, value);
        Assert.False(_reading.Take(150, out _));
    }

    [Fact]
    public void S24691_an_answer_after_the_tick_asked_is_shown_as_it_comes()
    {
        _reading.Begin(early: true);
        Assert.False(_reading.Take(50, out _));
        _reading.Ask();

        Assert.False(_reading.Keep(7, now: 100));
        Assert.False(_reading.Take(150, out _));
    }

    [Fact]
    public void S24691_a_read_that_was_asked_for_is_never_kept()
    {
        _reading.Begin(early: false);

        Assert.False(_reading.Keep(7, now: 100));
    }

    [Fact]
    public void S24691_an_answer_whose_tick_never_came_is_not_shown_later()
    {
        _reading.Begin(early: true);
        Assert.True(_reading.Keep(7, now: 100));

        Assert.False(_reading.Take(100 + EarlyReading<int>.FreshMs + 1, out _));
        Assert.False(_reading.Take(150, out _));
    }
}
