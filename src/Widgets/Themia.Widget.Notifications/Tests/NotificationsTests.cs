using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Notifications.Tests;

/// <summary>[S-16970] The notification list on the item base: a notification as an item, its order, its size and its page.</summary>
public sealed class NotificationsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 12, 10, 42, 0, TimeSpan.Zero);

    private static NotificationItem At(uint id, string app, string appName, string title, int minutesAgo, string body = "")
        => new(id, app, appName, title, body, Now.AddMinutes(-minutesAgo));

    private static readonly NotificationItem[] Sample =
    [
        At(1, "chat", "Chat", "Ana", 3, "See you at 11.\nBring the sketches."),
        At(2, "mail", "Outlook", "Dana", 21),
        At(3, "chat", "Chat", "Team", 30),
        At(4, "mail", "", "", 40),
    ];

    [Fact]
    public void S16970_a_notification_is_an_item_its_apps_icon_title_body_and_age()
    {
        var item = NotificationsSpec.Item(Sample[0], Now, Locale.En);

        Assert.Equal(("1", "Ana", "chat", "Chat"), (item.Id, item.Title, item.Lead!.Key, item.Note));
        Assert.Equal("See you at 11. Bring the sketches.", item.Subtitle);
        Assert.Equal(ItemEndKind.Text, item.End!.Kind);
        Assert.Equal(KitText.When(Locale.En, KitWhen.Instant(Sample[0].Arrived), KitTime.Compact, Now), item.End.Value);

        // A notification without a title is named after its app.
        Assert.Equal(NotificationRules.FallbackName("mail"), NotificationsSpec.Item(Sample[3], Now, Locale.En).Title);
    }

    [Fact]
    public void S16970_newest_first_or_together_by_app()
    {
        Assert.Equal([1u, 2u, 3u, 4u], NotificationsSpec.Ordered(Sample, byApp: false).Select(n => n.Id));
        Assert.Equal([1u, 3u, 2u, 4u], NotificationsSpec.Ordered(Sample, byApp: true).Select(n => n.Id));
    }

    [Fact]
    public void S20437_the_search_finds_a_notification_by_its_app_its_title_and_its_text()
    {
        var items = NotificationsSpec.Items(Sample, byApp: false);

        Assert.Equal(["2"], KitSearch.Found(items, "outlook").Select(i => i.Id));
        Assert.Equal(["1"], KitSearch.Found(items, "SKETCHES").Select(i => i.Id));
        Assert.Equal(["3"], KitSearch.Found(items, "chat team").Select(i => i.Id));
        Assert.Empty(KitSearch.Found(items, "invoice"));

        // A sender Windows gives no name is found by the one the item shows.
        Assert.Contains("4", KitSearch.Found(items, NotificationRules.FallbackName("mail")).Select(i => i.Id));
    }

    [Fact]
    public void S20437_the_search_reads_a_long_text_to_its_end()
    {
        // Failed first: the app's name and the text were cut at 200 characters together.
        var item = At(5, "chat", "Chat", "Ana", 1, string.Concat(Enumerable.Repeat("filler ", 60)) + "signature");
        Assert.Single(KitSearch.Found(KitItems.Clean(NotificationsSpec.Items([item], byApp: false)), "signature"));
    }

    [Fact]
    public void S16970_a_new_list_is_five_items_and_leaves_the_apps_name_out()
    {
        var config = new NotificationsConfig();
        Assert.Equal([ItemPart.Note], config.HiddenParts);

        // [S-17470] [S-19996] A new List is Dense: the app's 24 icon beside two lines, 40 a notification, five ([S-19929]); Regular 60.
        Assert.Equal((ItemStyle.List, ItemStyle.DenseList), (config.Style, ((IItemList)config).Arrangement));
        Assert.Equal(new SizeDip(300, HeadLayout.NaturalBand + (5 * 40)), new NotificationsModule().Descriptor.Sizing(config).Natural);
        Assert.Equal(HeadLayout.NaturalBand + (5 * 60), new NotificationsModule().Descriptor.Sizing(new NotificationsConfig { Density = ItemDensity.Regular }).Natural.Height);
        Assert.Equal(HeadLayout.NaturalBand + (5 * 30), new NotificationsModule().Descriptor.Sizing(new NotificationsConfig { Style = ItemStyle.Table, ColumnTitles = false }).Natural.Height);

        var wild = new NotificationsConfig { Density = (ItemDensity)9 };
        Assert.NotEmpty(wild.Repair());
        Assert.Equal(ItemDensity.Dense, wild.Density);

        var copy = (NotificationsConfig)new NotificationsConfig { Style = ItemStyle.Table, Density = ItemDensity.Compact, ByApp = true }.Clone();
        Assert.Equal((ItemStyle.Table, ItemDensity.Compact, true), (copy.Style, copy.Density, copy.ByApp));
    }

    [Fact]
    public void S16970_S19997_the_page_is_grouped_by_app_the_layout_the_kinds_own_lines()
    {
        var config = new NotificationsConfig();
        var menu = Build(config);

        Assert.Equal(
            [NotificationsStr.Notifications_ByApp.Text()],
            menu.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
        menu.Lines[0].Action!();
        Assert.True(config.ByApp);

        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text()], menu.StyleLines.Select(l => l.Text));
        Assert.Equal(["Icon", "Title", "Message", "App", "Time"], menu.StyleLines[1].Children!.Select(c => c.Text));

        // [S-20545] A Grid stands icon cells: their item style and item size, and no parts.
        config.Style = ItemStyle.Grid;
        Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text()], Build(config).StyleLines.Select(l => l.Text));
        config.Style = ItemStyle.Table;
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text()], Build(config).StyleLines.Select(l => l.Text));
        Assert.Equal([NotificationsStr.Notifications_ByApp.Text()], Build(config).Lines.Select(l => l.Text));
    }

    [Fact]
    public void S19995_S19996_the_kinds_are_list_grid_and_table_and_a_density_is_no_kind()
    {
        Assert.Equal([(int)ItemStyle.List, (int)ItemStyle.Grid, (int)ItemStyle.Table], ((IStyled)new NotificationsConfig()).Styles.Select(s => s.Value));

        // [S-6004] A stored Dense list or Compact list (they were styles) is a List in a new list's density.
        foreach (var old in new[] { ItemStyle.DenseList, ItemStyle.ColumnList })
        {
            var stored = new NotificationsConfig { Style = old };
            Assert.NotNull(WidgetStyles.Repair(stored));
            Assert.Equal((ItemStyle.List, ItemDensity.Dense), (stored.Style, stored.Density));
        }
    }

    [Fact]
    public void S20545_a_grid_stands_the_desktops_icon_cells_at_its_item_style_and_item_size()
    {
        var config = new NotificationsConfig { Style = ItemStyle.Grid };
        SizeDip Natural() => new NotificationsModule().Descriptor.Sizing(config).Natural;

        // A new grid: Medium, the name below the icon; three by two under the head.
        Assert.Equal(ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below), config.Cells());
        Assert.Equal(new SizeDip(240, HeadLayout.NaturalBand + 200), Natural());

        config.IconSize = DesktopIconSize.Large;
        Assert.Equal(ItemCells.Icons(DesktopIconSize.Large, DesktopIconLayout.Below), config.Cells());
        Assert.Equal(new SizeDip(390, HeadLayout.NaturalBand + 300), Natural());

        config.IconSize = DesktopIconSize.Small;
        config.IconLayout = DesktopIconLayout.IconOnly;
        Assert.Equal(ItemCells.Icons(DesktopIconSize.Small, DesktopIconLayout.IconOnly), config.Cells());
        Assert.Equal(HeadLayout.NaturalBand + 100, Natural().Height);

        // A List and a Table keep the base's own cells.
        Assert.Equal(ItemCells.Base, new NotificationsConfig().Cells());
        Assert.Equal(ItemCells.Base, new NotificationsConfig { Style = ItemStyle.Table }.Cells());

        var copy = (NotificationsConfig)config.Clone();
        Assert.Equal((DesktopIconLayout.IconOnly, DesktopIconSize.Small), (copy.IconLayout, copy.IconSize));
    }

    [Fact]
    public void S20546_a_cells_tooltip_says_everything_the_notification_says()
    {
        var age = KitText.When(Locale.En, KitWhen.Instant(Sample[0].Arrived), KitTime.Compact, Now);
        Assert.Equal(
            string.Join(Environment.NewLine, "Ana", "See you at 11. Bring the sketches.", "Chat", age),
            NotificationsSpec.Item(Sample[0], Now, Locale.En, inCell: true).Tooltip);

        // Named after its app, it says that name once.
        var untitled = NotificationsSpec.Item(Sample[3], Now, Locale.En, inCell: true);
        Assert.Single(untitled.Tooltip.Split(Environment.NewLine), untitled.Title);

        // A row draws its words itself: its tooltip stays what a click does.
        Assert.Equal(NotificationsStr.Panels_Notifications_Open.Format(Locale.En, ("app", "Chat")), NotificationsSpec.Item(Sample[0], Now, Locale.En).Tooltip);
    }

    private static WidgetMenuLines Build(NotificationsConfig config)
    {
        var menu = new WidgetMenuLines(() => { });
        new NotificationsModule().MenuLines(menu, config);
        return menu;
    }
}
