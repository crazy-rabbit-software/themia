using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-20160] [S-20290] Every kind with a head: its config carries the head whole, and its sizing reads it.</summary>
public sealed class HeadedConfigTests
{
    public static TheoryData<string> Kinds()
    {
        var kinds = new TheoryData<string>();
        foreach (var widget in ModuleCatalog.Widgets.Where(w => w.CreateDefault() is IHeaded))
        {
            kinds.Add(widget.Id.Value);
        }

        return kinds;
    }

    private static WidgetConfig Make(string kind, Action<HeadConfig> set)
    {
        var config = ModuleCatalog.Of(new WidgetId(kind)).CreateDefault();
        set(((IHeaded)config).Head);
        return config;
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20160_the_head_is_copied_stored_and_repaired(string kind)
    {
        var config = Make(kind, h => (h.Place, h.RollUp, h.RolledUp, h.HoverPeek, h.Peeking) = (HeadPlace.Bottom, true, true, false, true));

        var copy = Assert.IsAssignableFrom<IHeaded>(config.Clone()).Head;
        Assert.NotSame(((IHeaded)config).Head, copy);
        var json = JsonSerializer.Serialize(config, StateJson.WidgetConfig);
        Assert.DoesNotContain("peeking", json, StringComparison.OrdinalIgnoreCase);
        var back = Assert.IsAssignableFrom<IHeaded>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig)).Head;
        foreach (var head in new[] { copy, back })
        {
            Assert.Equal((HeadPlace.Bottom, true, true, false, false), (head.Place, head.RollUp, head.RolledUp, head.HoverPeek, head.Peeking));
        }

        var broken = Make(kind, h => (h.RollUp, h.RolledUp) = (false, true));
        Assert.NotEmpty(broken.Repair());
        Assert.False(((IHeaded)broken).Head.RolledUp);
        ((IHeaded)broken).Head = null!;
        broken.Repair();
        Assert.NotNull(((IHeaded)broken).Head);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20290_its_sizing_has_the_heads_band_and_loses_it_with_the_head_hidden(string kind)
    {
        var descriptor = ModuleCatalog.Of(new WidgetId(kind));
        WidgetSizing At(HeadPlace place) => descriptor.Sizing(Make(kind, h => h.Place = place));

        Assert.Equal(At(HeadPlace.Top).Natural, At(HeadPlace.Bottom).Natural);
        Assert.Equal(At(HeadPlace.Top).Min, At(HeadPlace.Bottom).Min);
        Assert.True(At(HeadPlace.Hidden).Min.Height < At(HeadPlace.Top).Min.Height, $"{kind}: hidden, its head still takes room");
    }

    [Fact]
    public void S20161_only_a_new_fence_rolls_up_by_itself()
        => Assert.Equal(["fence"], ModuleCatalog.Widgets.Where(w => w.CreateDefault() is IHeaded { Head.RollUp: true }).Select(w => w.Id.Value));

    [Fact]
    public void S20293_its_lines_say_where_it_stands_and_grey_what_a_hidden_head_cannot_do()
    {
        var config = Make("contacts", _ => { });
        var head = ((IHeaded)config).Head;
        IReadOnlyList<SettingsLine> Lines()
        {
            var menu = new WidgetMenuLines(() => { });
            ListLayoutLines.Head(menu, (IHeaded)config);
            Assert.All(menu.StyleLines, l => Assert.True(l.Glyph is not null && l.Shares is not null));
            return [.. menu.StyleLines];
        }

        // Off, the pointer's line has nothing to say and is not there (WR-136).
        Assert.Equal([Str.Kit_HeadPlace.Text(), Str.Kit_HeadRollUpOnClick.Text()], Lines().Select(l => l.Text));
        head.RollUp = true;
        Assert.Equal(Str.Kit_HeadPeek.Text(), Lines()[2].Text);

        // Hidden while rolled up: it stands open, the option greyed with why.
        head.RolledUp = true;
        Assert.IsType<SettingsChoice>(Lines()[0]).Options.Single(o => o.Text == Str.Kit_HeadPlaceHidden.Text()).Pick();
        Assert.Equal((HeadPlace.Hidden, false), (head.Place, head.RolledUp));
        var hidden = Lines();
        Assert.Equal(2, hidden.Count);
        Assert.Equal((true, Str.Kit_HeadHiddenWhy.Text()), (hidden[1].Disabled, hidden[1].Why));
    }
}
