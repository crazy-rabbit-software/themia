using Themia.Core.Geometry;
using Themia.Core.Shell;
using Themia.Core.SystemData;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23906] [S-23907] What is not drawn while nobody sees it, and drawn once when they do.</summary>
public sealed class SightTests
{
    private static readonly DeviceRect Work = new(0, 0, 3792, 2160);

    private static AboveWindow App(DeviceRect rect) => new(rect, OnScreen: true, Own: false, MaximizedWithCaption: true);

    [Fact]
    public void S23906_what_was_missed_is_drawn_once_when_it_is_seen_again()
    {
        var seen = true;
        var sight = new Sight(() => seen);
        var (one, other) = (new object(), new object());
        List<string> drawn = [];

        Assert.False(sight.Misses(one, () => drawn.Add("never")));
        seen = false;
        Assert.True(sight.Misses(one, () => drawn.Add("old")));
        Assert.True(sight.Misses(one, () => drawn.Add("new")));
        Assert.True(sight.Misses(other, () => drawn.Add("other")));
        Assert.Empty(drawn);

        seen = true;
        Assert.True(sight.Look());
        Assert.Equal(["new", "other"], drawn);
        sight.Look();
        Assert.Equal(2, drawn.Count);
    }

    [Fact]
    public void S23906_a_draw_after_the_cover_went_brings_the_others_too()
    {
        var seen = false;
        var sight = new Sight(() => seen);
        var drawn = 0;
        sight.Misses(new object(), () => drawn++);
        seen = true;
        Assert.False(sight.Misses(new object(), () => drawn += 100));
        Assert.Equal(1, drawn);
    }

    [Fact]
    public void S23906_one_that_throws_keeps_nobody_else_and_one_gone_is_not_drawn()
    {
        var seen = false;
        var sight = new Sight(() => seen);
        var gone = new object();
        var drawn = 0;
        sight.Misses(new object(), () => throw new InvalidOperationException());
        sight.Misses(gone, () => drawn += 100);
        sight.Misses(new object(), () => drawn++);
        sight.Forget(gone);
        seen = true;
        sight.Look();
        Assert.Equal(1, drawn);
    }

    [Fact]
    public void S23906_only_an_apps_window_over_the_whole_work_area_hides_the_widgets()
    {
        var maximised = App(new DeviceRect(-11, -11, 3814, 2182));
        Assert.Equal(1, ZOrderPolicy.HiddenBy(Work, [App(new DeviceRect(100, 100, 800, 600)), maximised]));
        Assert.Equal(-1, ZOrderPolicy.HiddenBy(Work, []));
        Assert.Equal(-1, ZOrderPolicy.HiddenBy(Work, [App(new DeviceRect(0, 0, 1896, 2160)), App(new DeviceRect(1896, 0, 1896, 2160))]));
        Assert.Equal(-1, ZOrderPolicy.HiddenBy(Work, [maximised with { SeeThrough = true }]));
        Assert.Equal(-1, ZOrderPolicy.HiddenBy(Work, [maximised with { OnScreen = false }]));
        Assert.Equal(-1, ZOrderPolicy.HiddenBy(Work, [maximised with { Own = true }]));
        Assert.Equal(-1, ZOrderPolicy.HiddenBy(Work, [maximised with { DesktopLayer = true }]));
    }

    [Fact]
    public void S23907_a_source_nobody_sees_is_read_seldom_and_at_once_when_they_do()
    {
        var start = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
        var last = long.MinValue;
        var reads = 0;
        for (var s = 0; s < 60; s++)
        {
            if (SystemCadence.IsDue(last, start.AddSeconds(s), SystemSource.Processes, out var period, idle: true))
            {
                last = period;
                reads++;
            }
        }

        Assert.Equal(6, reads);
        Assert.True(SystemCadence.IsDue(last, start.AddSeconds(59.2), SystemSource.Processes, out _));
    }
}
