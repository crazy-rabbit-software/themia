using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-804] [S-860] Who gets a key outside edit mode: the text box with the caret, or the holder's list or icons.</summary>
public class LeaseKeyRoutingTests
{
    public static TheoryData<WidgetKey> Every => [.. Enum.GetValues<WidgetKey>().Where(k => k != WidgetKey.Escape)];

    /// <summary>
    /// Issue #217: with a shortcut selected, the arrows typed in a note moved the shortcuts' selection and
    /// not the caret. A text box with focus keeps every key but Escape, the desktop's icons included: the
    /// surface asks this one rule for a widget's lease and for the desktop's own hold on the keys.
    /// </summary>
    [Theory]
    [MemberData(nameof(Every))]
    public void S804_issue_217_a_key_typed_in_a_text_box_is_never_the_selections(WidgetKey key)
    {
        Assert.Equal(LeaseKeyRoute.Pass, LeaseKeyRouting.Decide(KeyPhase.Preview, key, textFocused: true));
        Assert.Equal(LeaseKeyRoute.Pass, LeaseKeyRouting.Decide(KeyPhase.Bubble, key, textFocused: true));
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void S860_without_a_text_box_the_holder_gets_the_key_first(WidgetKey key)
    {
        Assert.Equal(LeaseKeyRoute.ToHolder, LeaseKeyRouting.Decide(KeyPhase.Preview, key, textFocused: false));
        Assert.Equal(LeaseKeyRoute.Pass, LeaseKeyRouting.Decide(KeyPhase.Bubble, key, textFocused: false));
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void S24061_enter_and_space_held_down_run_what_they_run_once(WidgetKey key)
    {
        Assert.Equal(key is WidgetKey.Enter or WidgetKey.Space ? LeaseKeyRoute.Drop : LeaseKeyRoute.ToHolder, LeaseKeyRouting.Decide(KeyPhase.Preview, key, textFocused: false, held: true));
        Assert.Equal(LeaseKeyRoute.Pass, LeaseKeyRouting.Decide(KeyPhase.Preview, key, textFocused: true, held: true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S804_escape_ends_the_lease_after_the_box_had_its_turn(bool textFocused)
    {
        Assert.Equal(LeaseKeyRoute.Pass, LeaseKeyRouting.Decide(KeyPhase.Preview, WidgetKey.Escape, textFocused));
        Assert.Equal(LeaseKeyRoute.EndLease, LeaseKeyRouting.Decide(KeyPhase.Bubble, WidgetKey.Escape, textFocused));
    }
}
