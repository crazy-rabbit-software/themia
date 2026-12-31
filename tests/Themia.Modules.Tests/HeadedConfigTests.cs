using Themia.Modules.Tests.Modules;
using System.Text.Json;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Folder;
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

    /// <summary>The first line of every headed kind's Content tab is its title's, whoever adds it, and what is typed there is the title it keeps.</summary>
    [Theory]
    [MemberData(nameof(Kinds))]
    public void S24837_the_title_is_typed_on_the_content_tab(string kind)
    {
        var config = Make(kind, _ => { });
        var headed = (IHeaded)config;
        var menu = new WidgetMenuLines(() => { });
        ListLayoutLines.HeadTitle(menu, headed);
        if (headed.HasTitleLine)
        {
            Assert.Empty(menu.Lines);
            return;
        }

        var line = Assert.IsType<SettingsAsk>(Assert.Single(menu.Lines));
        line.Done("  My own words ");
        Assert.Equal("My own words", headed.OwnTitle);
        Assert.Equal("My own words", Assert.IsAssignableFrom<IHeaded>(config.Clone()).OwnTitle);
        menu.Lines.Clear();
        ListLayoutLines.HeadTitle(menu, headed);
        Assert.IsType<SettingsAsk>(menu.Lines[0]).Done(string.Empty);
        Assert.Equal(string.Empty, headed.OwnTitle);

        headed.Head.Place = HeadPlace.Hidden;
        menu.Lines.Clear();
        ListLayoutLines.HeadTitle(menu, headed);
        Assert.True(menu.Lines[0].Disabled);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20160_the_head_is_copied_stored_and_repaired(string kind)
    {
        var config = Make(kind, h => (h.Place, h.RollUp, h.RolledUp, h.Peeking) = (HeadPlace.Bottom, true, true, true));

        var copy = Assert.IsAssignableFrom<IHeaded>(config.Clone()).Head;
        Assert.NotSame(((IHeaded)config).Head, copy);
        var json = JsonSerializer.Serialize(config, StateJson.WidgetConfig);
        Assert.DoesNotContain("peeking", json, StringComparison.OrdinalIgnoreCase);
        var back = Assert.IsAssignableFrom<IHeaded>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig)).Head;
        foreach (var head in new[] { copy, back })
        {
            Assert.Equal((HeadPlace.Bottom, true, true, false), (head.Place, head.RollUp, head.RolledUp, head.Peeking));
        }

        var broken = Make(kind, h => (h.RollUp, h.RolledUp) = (false, true));
        Assert.NotEmpty(broken.Repair());
        Assert.False(((IHeaded)broken).Head.RolledUp);
        var strange = Make(kind, h => (h.Place, h.Title) = ((HeadPlace)9, "Desk"));
        Assert.NotEmpty(strange.Repair());
        Assert.Equal((HeadPlace.Top, "Desk"), (((IHeaded)strange).Head.Place, Assert.IsAssignableFrom<IHeaded>(strange.Clone()).Head.Title));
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

        // A folder browser's new card is one size whatever its bands: it holds any number of rows. The Recycle Bin's is one row, too
        // low for a title bar ([S-21694]), and so is a Bluetooth device's ([S-21672]).
        if (descriptor.CreateDefault() is not FileListConfig && kind is not ("recycleBin" or "bluetoothDevice"))
        {
            // [S-24632] A list is never lower than the least one, its title bar hidden or not.
            Assert.True(At(HeadPlace.Hidden).Natural.Height < At(HeadPlace.Top).Natural.Height || At(HeadPlace.Hidden).Natural.Height == HeadForms.ListTall, $"{kind}: hidden, its head still takes room");
        }
    }

    [Fact]
    public void S20161_no_new_widget_rolls_up()
        => Assert.Equal([], ModuleCatalog.Widgets.Where(w => w.CreateDefault() is IHeaded { Head.RollUp: true }).Select(w => w.Id.Value));

    [Fact]
    public void S20293_a_lists_layout_tab_reads_the_lists_lines_then_the_kinds_own_then_the_heads()
    {
        static string[] Layout(string kind, string style)
        {
            var config = WidgetConfig.CreateDefault(new WidgetId(kind));
            _ = WidgetStyles.Set(config, WidgetStyles.Find(new WidgetId(kind), style)!.Value.Value);

            // As the host builds them: the module's, then the head's.
            var menu = new WidgetMenuLines(() => { });
            ModuleRegistry.Widgets.Single(m => m.Descriptor.Id.Value == kind).MenuLines(menu, config);
            ListLayoutLines.Head(menu, (IHeaded)config);
            return [.. menu.StyleLines.Select(l => l.Text)];
        }

        string[] head = [Str.Kit_HeadPlace.Text(), Str.Kit_HeadIcon.Text(), Str.Kit_HeadRollUpOnClick.Text()];
        string[] icons = [Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text()];
        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text(), .. head], Layout("contacts", "list"));
        Assert.Equal([.. icons, .. head], Layout("contacts", "grid"));
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text(), .. head], Layout("contacts", "table"));

        // A Folder: under the list's lines its details (one alone on the level itself, [S-19003]), a Table's columns and the extensions.
        string[] own = [Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details), Str.Folder_ShowExtMenu.Text()];
        var path = FolderStr.Folder_Settings_Path.Text();
        Assert.Equal([Str.Kit_Density.Text(), .. own, .. head], Layout("folder", "list"));
        Assert.Equal([.. icons, path, own[1], .. head], Layout("folder", "grid"));
        Assert.Equal([Str.Items_ColumnTitles.Text(), path, "Details columns", own[1], .. head], Layout("folder", "details"));
    }

    [Fact]
    public void S20293_its_lines_say_where_it_stands_and_grey_what_a_hidden_head_cannot_do()
    {
        var config = Make("contacts", _ => { });
        var head = ((IHeaded)config).Head;
        IReadOnlyList<SettingsLine> Lines()
        {
            var menu = new WidgetMenuLines(() => { });
            ListLayoutLines.Head(menu, (IHeaded)config);
            Assert.All(menu.StyleLines.Where(l => l is not SettingsIcon), l => Assert.True(l.Glyph is not null && l.Shares is not null));
            return [.. menu.StyleLines];
        }

        Assert.Equal([Str.Kit_HeadPlace.Text(), Str.Kit_HeadIcon.Text(), Str.Kit_HeadRollUpOnClick.Text()], Lines().Select(l => l.Text));

        // WR-190: rolling up on, there is still nothing about the pointer.
        head.RollUp = true;
        Assert.Equal(3, Lines().Count);

        // Hidden while rolled up: it stands open, the option greyed with why.
        head.RolledUp = true;
        Assert.IsType<SettingsChoice>(Lines()[0]).Options.Single(o => o.Text == Str.Kit_HeadPlaceHidden.Text()).Pick();
        Assert.Equal((HeadPlace.Hidden, false), (head.Place, head.RolledUp));
        var hidden = Lines();
        Assert.Equal(3, hidden.Count);
        Assert.Equal((true, Str.Kit_HeadHiddenWhy.Text()), (hidden[1].Disabled, hidden[1].Why));
        Assert.Equal((true, Str.Kit_HeadHiddenWhy.Text()), (hidden[2].Disabled, hidden[2].Why));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S23800_every_kind_with_a_title_bar_takes_an_icon_and_starts_with_none(string kind)
    {
        var config = Make(kind, _ => { });
        var head = ((IHeaded)config).Head;
        Assert.Equal(string.Empty, head.Icon);

        // As the host adds them: right after where the title stands, its first cell None, picked in place and saved at once.
        var saves = 0;
        var menu = new WidgetMenuLines(() => saves++);
        HostLines.Add(menu, config);
        var lines = menu.StyleLines.ToList();
        var line = Assert.IsType<SettingsIcon>(Assert.Single(lines, l => l.Text == Str.Kit_HeadIcon.Text()));
        Assert.Equal(Str.Kit_HeadPlace.Text(), lines[lines.IndexOf(line) - 1].Text);
        Assert.Equal((null, Str.Common_None.Text()), (line.Current, line.DefaultName));

        // One widget's own, as its title is: the page of several offers neither.
        Assert.Null(line.Shares);

        line.Set(Glyphs.Flag);
        Assert.Equal((Glyphs.Flag, 1), (head.Icon, saves));

        // A copy and what is stored keep it (an export is what is stored).
        var stored = JsonSerializer.Serialize(config, StateJson.WidgetConfig);
        Assert.Equal(Glyphs.Flag, ((IHeaded)config.Clone()).Head.Icon);
        Assert.Equal(Glyphs.Flag, Assert.IsAssignableFrom<IHeaded>(JsonSerializer.Deserialize(stored, StateJson.WidgetConfig)).Head.Icon);
        Assert.DoesNotContain(config.Repair(), r => r.Contains("icon", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(Glyphs.Flag, head.Icon);

        line.Set(null);
        Assert.Equal(string.Empty, head.Icon);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S23801_what_is_no_icon_is_cleared_loudly(string kind)
    {
        foreach (var wrong in new[] { "Work", "a", "\U0001F600", null! })
        {
            var config = Make(kind, h => h.Icon = wrong);
            Assert.Contains(config.Repair(), r => r.Contains("title bar's icon", StringComparison.Ordinal));
            Assert.Equal(string.Empty, ((IHeaded)config).Head.Icon);
        }
    }
}
