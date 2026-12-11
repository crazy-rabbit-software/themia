using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-2352] A searchable list of ticked lines (owner, 2026-12-11: "hidden apps should just be a searchable list with a tick
/// mark when the app is shown"): the lookup's box over its own lines, every line a toggle, filtered by its words as typed.
/// </summary>
public sealed class SettingsTicksTests
{
    private static SettingsTicks List(params (string Text, bool On)[] lines)
        => new("apps", "Shown apps", null, "Search apps", [.. lines.Select(l => new SettingsToggle(l.Text, l.Text, null, l.On, _ => { }))]);

    [Fact]
    public void S2352_it_is_drawn_as_a_lookup_never_a_page_of_its_own()
    {
        Assert.Equal(SettingsRowKind.Lookup, SettingsRows.KindOf(List(("Code", true))));

        // One card of its own, like any lookup: never a sub-page.
        Assert.Single(SettingsRows.Cards([List(("Code", true), ("Edge", false))]));
    }

    [Fact]
    public void S2352_nothing_typed_lists_every_line_in_its_order()
    {
        var list = List(("Visual Studio Code", true), ("Microsoft Edge", false), ("Spotify", true));
        Assert.Equal(["Visual Studio Code", "Microsoft Edge", "Spotify"], list.Matching(null).Select(l => l.Text));
        Assert.Equal(3, list.Matching("   ").Count);
    }

    [Fact]
    public void S2352_typing_keeps_the_lines_whose_words_hold_it_in_any_case()
    {
        var list = List(("Visual Studio Code", true), ("Microsoft Edge", false), ("Spotify", true));
        Assert.Equal(["Visual Studio Code"], list.Matching(" code ").Select(l => l.Text));
        Assert.Equal(["Microsoft Edge"], list.Matching("EDGE").Select(l => l.Text));
        Assert.Equal(["Visual Studio Code", "Microsoft Edge", "Spotify"], list.Matching("o").Select(l => l.Text));
        Assert.Empty(list.Matching("zoom"));
    }

    [Fact]
    public void S2352_each_line_keeps_its_tick_and_its_flip()
    {
        bool? flipped = null;
        var list = new SettingsTicks("apps", "Shown apps", null, "Search apps", [new SettingsToggle("code", "Code", null, true, on => flipped = on)]);
        var line = Assert.Single(list.Matching("co"));
        Assert.True(line.On);
        line.Set(!line.On);
        Assert.False(flipped);
    }
}
