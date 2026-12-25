using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-7013] The kit's short times, and the actions an account widget keeps ([S-556], [S-1280]..[S-1287]).
/// </summary>
public sealed class KitLinedTests
{
    [Fact]
    public void S548_compact_times_and_table_stamps()
    {
        var now = new DateTimeOffset(2026, 10, 14, 15, 0, 0, TimeSpan.FromHours(2));
        var en = Locale.En;

        Assert.Equal(KitText.Compact(en, now.AddMinutes(-4), now), KitText.When(en, KitWhen.Instant(now.AddMinutes(-4)), KitTime.Compact, now));
        Assert.Equal("4m", KitText.Compact(en, now.AddMinutes(-4), now));
        Assert.Equal(KitText.Compact(en, now, now), KitText.Compact(en, now.AddMinutes(3), now)); // a clock ahead reads "now"
        Assert.Equal(LocaleFormat.Time(en, now.AddHours(-2).DateTime), KitText.Stamp(en, now.AddHours(-2), now));
        Assert.Equal(LocaleFormat.WeekdayName(en, now.AddDays(-3).DayOfWeek, NameWidth.Short), KitText.Stamp(en, now.AddDays(-3), now));
    }

    [Fact]
    public void S7013_an_open_the_view_carries_out_runs_without_an_address()
    {
        Assert.True(new KitAction(KitActionKind.Open, "Open", Id: "open").Runnable);
        Assert.False(new KitAction(KitActionKind.Open, "Open").Runnable);
        Assert.True(new KitAction(KitActionKind.Change, "Archive", Id: "archive").Runnable);
        Assert.NotNull(KitMenu.Primary([new KitAction(KitActionKind.Open, "Open", Id: "open")]));
    }

    [Fact]
    public void S7013_changes_follow_the_web_pages_in_the_items_group_in_the_specs_order()
    {
        var lines = KitMenu.Lines(
        [
            new(KitActionKind.Open, "Open", Id: "open"),
            new(KitActionKind.OpenTo, "Reply", Id: "reply"),
            new(KitActionKind.Change, "Mark as read", Id: "read"),
            new(KitActionKind.Change, "Archive", Id: "archive"),
            new(KitActionKind.CopyText, "Copy subject", Text: "s"),
            new(KitActionKind.Delete, "Delete", Id: "delete"),
        ]);

        Assert.Equal(["Open", "Reply", "Mark as read", "Archive", "Copy subject", "Delete"], lines.Select(l => l.Action.Label));
    }
}
