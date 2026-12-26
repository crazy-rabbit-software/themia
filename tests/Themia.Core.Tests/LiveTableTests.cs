using System.Runtime.CompilerServices;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

public sealed class LiveTableTests
{
    /// <summary>A text as WinUI's: once nothing holds it, it is finalized while something waiting for the same still names it.</summary>
    private sealed class Text
    {
        public static Text? Finalized;

        ~Text() => Finalized = this;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Add(LiveTable<Text, int> live, ConditionalWeakTable<Text, object> plain)
    {
        var gone = new Text();
        live.Set(gone, 1);
        plain.Add(gone, live);
    }

    [Fact]
    public void S24181_what_nothing_holds_any_more_is_not_gone_through()
    {
        var live = new LiveTable<Text, int>();
        var plain = new ConditionalWeakTable<Text, object>();
        var held = new Text();
        live.Set(held, 2);
        Add(live, plain);
        GC.Collect();
        GC.WaitForPendingFinalizers();

        Assert.NotNull(Text.Finalized);
        Assert.Single(plain); // the platform's own table still names it
        Assert.Equal([(held, 2)], live.Live());
        GC.KeepAlive(held);
    }

    [Fact]
    public void S24181_what_is_held_is_kept_with_its_last_value()
    {
        var live = new LiveTable<string, int>();
        var key = new string('a', 3);
        live.Set(key, 1);
        live.Set(key, 2);
        GC.Collect();

        Assert.True(live.TryGet(key, out var value));
        Assert.Equal(2, value);
        Assert.False(live.TryGet("other", out _));
        Assert.Equal([(key, 2)], live.Live());
    }
}
