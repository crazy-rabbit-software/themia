using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-4863] The bin's Empty rule (the SDK's RecycleBinState), which the widget's button and a shortcut's menu both read. Moved from ShortcutsTests, which went with the Shortcuts widget, unchanged.</summary>
public sealed class RecycleBinStateTests
{
    [Fact]
    public void S4863_empty_is_offered_only_with_items_and_not_twice_at_once()
    {
        Assert.True(RecycleBinState.CanEmpty(new RecycleBinState(3, 100), emptying: false));
        Assert.False(RecycleBinState.CanEmpty(new RecycleBinState(3, 100), emptying: true));
        Assert.False(RecycleBinState.CanEmpty(new RecycleBinState(0, 0), emptying: false));
        Assert.False(RecycleBinState.CanEmpty(null, emptying: false));
    }

    [Fact]
    public void S21690_the_bin_may_hold_what_every_drive_that_is_there_and_uses_it_allows()
    {
        BinAllowance[] drives = [new(1000, Off: false, Present: true), new(500, Off: false, Present: true), new(9000, Off: true, Present: true), new(9000, Off: false, Present: false)];
        Assert.Equal(1500L << 20, BinAllowance.Sum(drives));

        // A drive that does not say how much makes the sum too small: not known, never a bar that is too full.
        Assert.Null(BinAllowance.Sum([.. drives, new(null, Off: false, Present: true)]));
        Assert.Null(BinAllowance.Sum([]));
    }

    [Fact]
    public void S21690_how_full_it_is_stays_between_none_and_all()
    {
        Assert.Equal(0.5, new RecycleBinState(2, 50, 100).Share);
        Assert.Equal(1, new RecycleBinState(2, 500, 100).Share);
        Assert.Null(new RecycleBinState(2, 50).Share);
        Assert.Null(new RecycleBinState(2, 50, 0).Share);
    }
}
