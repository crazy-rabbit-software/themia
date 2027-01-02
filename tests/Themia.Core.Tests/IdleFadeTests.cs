using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Tests;

/// <summary>[S-25019] Widgets that nobody uses fade, and come back the moment somebody does.</summary>
public class IdleFadeTests
{
    private static readonly TimeSpan After = TimeSpan.FromSeconds(10);

    private static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);

    private static FadeCard Card(string id, double x, bool fades = true, bool used = false, string? fence = null, double width = 100)
        => new(id, new DipRect(x, 100, width, 100), fence, fades, used);

    private static IdleFade Of(params FadeCard[] cards)
    {
        var fade = new IdleFade();
        fade.Stand(cards);
        return fade;
    }

    [Fact]
    public void S25019_a_widget_fades_when_its_time_is_up_and_then_nothing_is_due()
    {
        var fade = Of(Card("a", 0));
        Assert.Equal(After, fade.Pass(At(0), After, allUsed: false));
        Assert.Equal(At(4), fade.Pass(At(6), After, allUsed: false));
        Assert.False(fade.IsFaded("a"));

        Assert.Null(fade.Pass(At(10), After, allUsed: false));
        Assert.True(fade.IsFaded("a"));
        Assert.Null(fade.Pass(At(500), After, allUsed: false));
    }

    [Fact]
    public void S25019_switched_off_everything_is_whole_and_nothing_is_due()
    {
        var fade = Of(Card("a", 0));
        fade.Pass(At(0), After, false);
        fade.Pass(At(10), After, false);
        Assert.Null(fade.Pass(At(11), null, false));
        Assert.False(fade.IsFaded("a"));
    }

    [Fact]
    public void S25021_near_the_pointer_it_is_whole_at_once_and_its_time_starts_as_the_pointer_leaves()
    {
        var fade = Of(Card("a", 0), Card("b", 400));
        fade.Pass(At(0), After, false);
        fade.Pass(At(10), After, false);

        Assert.False(fade.PointAt(new DipPoint(100 + IdleFade.Reach + 1, 150)));
        Assert.True(fade.PointAt(new DipPoint(100 + IdleFade.Reach, 150)));
        Assert.False(fade.PointAt(new DipPoint(50, 150)));
        Assert.Null(fade.Pass(At(20), After, false));
        Assert.False(fade.IsFaded("a"));
        Assert.True(fade.IsFaded("b"));

        Assert.True(fade.PointAt(null));
        Assert.Equal(After, fade.Pass(At(60), After, false));
        Assert.False(fade.IsFaded("a"));
        fade.Pass(At(70), After, false);
        Assert.True(fade.IsFaded("a"));
    }

    [Fact]
    public void S25021_what_asks_for_attention_or_has_the_keys_stays_and_so_does_all_of_it_in_edit_mode()
    {
        var fade = Of(Card("a", 0, used: true), Card("b", 400));
        fade.Pass(At(0), After, false);
        Assert.Null(fade.Pass(At(30), After, false));
        Assert.False(fade.IsFaded("a"));
        Assert.True(fade.IsFaded("b"));

        Assert.Null(fade.Pass(At(31), After, allUsed: true));
        Assert.False(fade.IsFaded("b"));
        Assert.Equal(After, fade.Pass(At(40), After, false));

        // It no longer asks: its time starts there.
        fade.Stand([Card("a", 0), Card("b", 400)]);
        fade.Pass(At(49), After, false);
        Assert.Equal(After - At(1), fade.Pass(At(50), After, false));
        Assert.True(fade.IsFaded("b"));
        Assert.False(fade.IsFaded("a"));
    }

    [Fact]
    public void S25020_a_fence_fades_with_its_icons_and_comes_back_with_them()
    {
        var fade = Of(Card("icon", 10, fades: false, fence: "fence", width: 20), Card("fence", 0), Card("free", 300, fades: false));
        fade.Pass(At(0), After, false);
        fade.Pass(At(10), After, false);
        Assert.True(fade.IsFaded("fence"));
        Assert.True(fade.IsFaded("icon"));
        Assert.False(fade.IsFaded("free"));

        fade.PointAt(new DipPoint(90, 190));
        fade.Pass(At(11), After, false);
        Assert.False(fade.IsFaded("icon"));
    }

    [Fact]
    public void S25020_joined_cards_fade_as_one()
    {
        var body = new DipRect(0, 100, 200, 100);
        var fade = Of(new FadeCard("a", body, null, true, false), new FadeCard("b", body, null, true, false));
        Assert.Single(fade.Units);
        fade.Pass(At(0), After, false);
        fade.Pass(At(10), After, false);
        fade.PointAt(new DipPoint(190, 150));
        fade.Pass(At(11), After, false);
        Assert.False(fade.IsFaded("a"));
        Assert.False(fade.IsFaded("b"));
    }

    [Fact]
    public void S25020_an_excepted_widget_never_fades_nor_do_the_icons_of_an_excepted_fence()
    {
        var fade = Of(Card("fence", 0, fades: false), Card("icon", 0, fades: false, fence: "fence"));
        Assert.Null(fade.Pass(At(0), After, false));
        Assert.Null(fade.Pass(At(99), After, false));
        Assert.False(fade.IsFaded("fence"));
        Assert.False(fade.IsFaded("icon"));
    }

    [Fact]
    public void S25020_a_layout_pass_keeps_what_faded_faded_and_forgets_what_went()
    {
        var fade = Of(Card("a", 0), Card("b", 400));
        fade.Pass(At(0), After, false);
        fade.Pass(At(10), After, false);

        fade.Stand([Card("a", 20), Card("c", 600)]);
        Assert.Equal(After, fade.Pass(At(11), After, false));
        Assert.True(fade.IsFaded("a"));
        Assert.False(fade.IsFaded("b"));
        Assert.False(fade.IsFaded("c"));
    }

    [Fact]
    public void S25021_a_touch_starts_the_time_again_for_all()
    {
        var fade = Of(Card("a", 0));
        fade.Pass(At(0), After, false);
        fade.Pass(At(10), After, false);
        fade.Touch(At(20));
        Assert.Equal(After, fade.Pass(At(20), After, false));
        Assert.False(fade.IsFaded("a"));
    }

    [Fact]
    public void S25022_off_by_default_and_then_not_in_the_file_held_to_its_ranges()
    {
        var design = new DesignState();
        Assert.False(design.FadeUnused);
        Assert.DoesNotContain("fade", JsonSerializer.Serialize(design, StateJson.Options), StringComparison.OrdinalIgnoreCase);

        design = JsonSerializer.Deserialize<DesignState>("""{"fadeUnused":true,"fadeAfterSeconds":0,"fadeStrength":7}""", StateJson.Options)!;
        Assert.Equal(2, design.Repair().Count(r => r.Contains("fade", StringComparison.Ordinal)));
        Assert.Equal(DesignNumbers.FadeAfter.Min, design.FadeAfterSeconds);
        Assert.Equal(DesignNumbers.FadeStrength.Max, design.FadeStrength);

        var clone = design.Clone();
        Assert.Equal((true, design.FadeAfterSeconds, design.FadeStrength), (clone.FadeUnused, clone.FadeAfterSeconds, clone.FadeStrength));
    }
}
