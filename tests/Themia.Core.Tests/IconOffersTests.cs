using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23460]..[S-23462] Add icon: what of this PC it offers, which of it the view has, and how the icons stand under their headings.</summary>
public sealed class IconOffersTests
{
    private static readonly DriveEntry[] Drives =
    [
        new(@"C:\", VolumeKind.Fixed, DriveState.Ready, "Windows", Total: 100, Free: 40),
        new(@"E:\", VolumeKind.Removable, DriveState.Ready, "Photos", Total: 100, Free: 40),
    ];

    private static readonly BluetoothSnapshot Paired = new(BluetoothStatus.Ok, [new("Headphones", "bt-1", true, BluetoothDeviceKind.Audio, 80)]);

    private static readonly NetworkLinksSnapshot Networks = new(NetworkLinksStatus.Ok, WifiRadio.On,
        [new WifiNetwork("Office", false), new WifiNetwork("Home", true)], [new NetworkAdapterEntry("a-1", "Ethernet", AdapterMedium.Ethernet, true)]);

    private static IReadOnlyList<IconOffer> Offers(Arrangement? layout = null, NetworkLinksSnapshot? networks = null, DeskReadingFacts? readings = null)
        => IconOffers.ThisPc(Locale.En, "Shortcut", new DeskThingPc(Drives, Paired, new DeviceBatterySnapshot(DeviceBatteryStatus.Ok, []), networks ?? Networks, readings ?? DeskReadingFacts.None, Hibernates: false), layout);

    [Fact]
    public void S23460_a_shortcut_then_this_pcs_drives_devices_networks_and_adapters_each_group_together()
    {
        var all = Offers();
        Assert.Equal(QuickToggleRules.All.Count, all.Count(o => o.Group == IconGroup.QuickSettings));
        Assert.Equal(PowerActionRules.All.Count - 1, all.Count(o => o.Group == IconGroup.Power));
        Assert.Equal(all.Select(o => o.Group).Order(), all.Select(o => o.Group));
        IReadOnlyList<IconOffer> offers = [.. all.Where(o => o.Group is not (IconGroup.QuickSettings or IconGroup.Power or IconGroup.Weather or IconGroup.Markets or IconGroup.CalendarMail or IconGroup.Music))];

        Assert.Equal(["Shortcut", "Windows (C:)", "Photos (E:)", "Headphones", "CPU", "Memory", "GPU", "Network", "Ping", "Home", "Office", "Ethernet"], offers.Select(o => o.Name));
        Assert.Equal([IconGroup.Own, IconGroup.Drives, IconGroup.Drives, IconGroup.Devices, .. Enumerable.Repeat(IconGroup.System, 5), IconGroup.Wifi, IconGroup.Wifi, IconGroup.Adapters], offers.Select(o => o.Group));
        Assert.True(offers[0].Waits);
        Assert.All(offers.Skip(1), o => Assert.True(o.Thing!.Chosen));
        Assert.All(offers, o => Assert.False(o.Placed));
    }

    [Fact]
    public void S23460_S24065_a_feed_not_read_yet_offers_nothing_and_what_every_pc_has_is_always_there()
    {
        var bare = IconOffers.ThisPc(Locale.En, "Shortcut", new DeskThingPc([], BluetoothSnapshot.Of(BluetoothStatus.Loading), DeviceBatterySnapshot.Loading, NetworkLinksSnapshot.Of(NetworkLinksStatus.Loading), DeskReadingFacts.None, Hibernates: false), null);
        Assert.Equal(["Shortcut", "CPU", "Memory", "GPU", "Network", "Ping"], bare.Where(o => o.Group <= IconGroup.System).Select(o => o.Name));
        Assert.All(bare.Where(o => o.Group > IconGroup.System), o => Assert.True(o.Group is IconGroup.QuickSettings or IconGroup.Power or IconGroup.Weather or IconGroup.Markets or IconGroup.CalendarMail or IconGroup.Music));
    }

    [Fact]
    public void S24065_a_battery_and_a_temperature_are_offered_only_where_this_pc_has_them()
    {
        var all = Offers(readings: new DeskReadingFacts(Battery: true, CpuTemperature: true, GpuTemperature: true)).Where(o => o.Group == IconGroup.System);
        Assert.Equal(["CPU", "Memory", "GPU", "Network", "Battery", "CPU temperature", "GPU temperature", "Ping"], all.Select(o => o.Name));
    }

    [Fact]
    public void S24074_S24075_what_has_to_be_chosen_first_is_one_tile_that_waits_and_is_never_marked()
    {
        var view = ViewState.Create("Home");
        view.Add(new WidgetInstance { Id = "w", Rect = new FracRect(0, 0, 0.1, 0.1), Config = new DeskIconFake { Thing = new() { Kind = DeskThingKind.Weather } } });
        var web = Offers(view.Design).Where(o => o.Group is IconGroup.Weather or IconGroup.Markets).ToList();
        Assert.Equal(["Weather", "Stock or coin"], web.Where(o => o.Waits).Select(o => o.Name));
        Assert.Equal(DeskThingKind.Rate, Assert.Single(web, o => !o.Waits).Thing!.Kind);
        Assert.All(web, o => Assert.False(o.Placed));
    }

    [Fact]
    public void S24161_a_contact_is_one_tile_beside_the_calendar_and_the_mail_that_asks_who()
    {
        var own = Offers().Where(o => o.Group == IconGroup.CalendarMail).ToList();
        Assert.Equal(["Calendar", "Mail", "Contact"], own.Select(o => o.Name));
        Assert.Equal(["Contact"], own.Where(o => o.Waits).Select(o => o.Name));
        Assert.Equal("Calendar, mail and contacts", IconOffers.Heading(IconGroup.CalendarMail, "Home"));
    }

    [Fact]
    public void S23460_an_offers_key_is_the_same_at_every_read_usable_as_an_icons_id_and_says_no_name()
    {
        var offers = Offers();

        Assert.Equal(offers.Select(o => o.Key), Offers().Select(o => o.Key));
        Assert.Equal(offers.Count, offers.Select(o => o.Key).Distinct(DesktopItemKeys.Comparer).Count());
        Assert.All(offers, o => Assert.True(DesktopItemKeys.IsOwn(o.Key) && DesktopItemKeys.IsOwnId(o.Key[DesktopItemKeys.OwnPrefix.Length..])));
        Assert.All(offers.Where(o => o.Thing is { Chosen: true }), o => Assert.DoesNotContain(o.Thing!.Id, o.Key, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void S23461_what_the_view_has_an_icon_of_is_marked_whatever_it_was_called_and_nothing_else()
    {
        var view = ViewState.Create("Home");
        DeskThing[] things = [new() { Kind = DeskThingKind.Drive, Id = @"e:\", Name = "Old name" }, new() { Kind = DeskThingKind.Wifi, Id = "Home", Name = "Home" }, new() { Kind = DeskThingKind.Drive }];
        view.AddRange(things.Select(t => new WidgetInstance { Id = t.Kind + t.Id, Rect = new FracRect(0, 0, 0.1, 0.1), Config = new DeskIconFake { Thing = t } }));

        Assert.Equal(["Photos (E:)", "Home"], Offers(view.Design).Where(o => o.Placed).Select(o => o.Name));
    }

    [Fact]
    public void S13702_the_search_matches_every_word_of_a_name_or_its_groups_in_any_case()
    {
        var offers = Offers();

        Assert.Equal(["Photos (E:)"], IconOffers.Matching(offers, "PHOTOS", "Home").Select(o => o.Name));
        Assert.Equal(["Home", "Office"], IconOffers.Matching(offers, " networks  wi-fi ", "Home").Select(o => o.Name));
        Assert.Same(offers, IconOffers.Matching(offers, "   ", "Home"));
        Assert.Empty(IconOffers.Matching(offers, "zebra", "Home"));
    }

    [Fact]
    public void S24145_the_icons_not_on_the_view_stand_under_its_name_and_are_found_by_it()
    {
        IReadOnlyList<IconOffer> page = [IconOffer.Of(new DesktopItem(@"C:\Desk\Budget.xlsx", "Budget.xlsx", DesktopItemKind.File)), .. Offers()];

        Assert.Equal("Not on Work", IconOffers.Heading(IconGroup.Desktop, " Work "));
        Assert.Equal(["Budget.xlsx"], IconOffers.Matching(page, "not on work", "Work").Select(o => o.Name));
        Assert.All(Enum.GetValues<IconGroup>(), g => Assert.NotEmpty(IconOffers.Heading(g, "Work")));
    }

    private static readonly SizeDip Box = new(100, 120);

    private static IconSheet Lay(double width, double page, params (IconGroup Group, int Count)[] groups)
        => IconOffers.Lay([.. groups.SelectMany(g => Enumerable.Repeat(g.Group, g.Count))], width, page, Box, 30, _ => 140);

    [Fact]
    public void S24150_each_group_is_a_column_its_icons_under_one_another_the_same_room_between_all()
    {
        var sheet = Lay(680, 760, (IconGroup.Own, 1), (IconGroup.Drives, 3), (IconGroup.Devices, 2), (IconGroup.Wifi, 1));

        // One column is as wide as its heading, and what the page has to spare stands between them.
        Assert.Equal([(IconGroup.Own, 0.0, 0.0), (IconGroup.Drives, 180, 0), (IconGroup.Devices, 360, 0), (IconGroup.Wifi, 540, 0)], sheet.Headings.Select(h => (h.Group, h.Box.X, h.Box.Y)));
        Assert.Equal([(0.0, 30.0), (180, 30), (180, 150), (180, 270), (360, 30), (360, 150), (540, 30)], sheet.Cells.Select(c => (c.X, c.Y)));
        Assert.Equal(390, sheet.Height);

        // On a page with far more room the columns stay together.
        Assert.Equal(140 + IconOffers.Widest, Lay(3000, 760, (IconGroup.Own, 1), (IconGroup.Drives, 3)).Headings[1].Box.X);
    }

    [Fact]
    public void S24150_a_group_of_many_icons_takes_columns_of_its_own_under_one_heading()
    {
        var sheet = Lay(900, 760, (IconGroup.QuickSettings, 13), (IconGroup.Wifi, 1));

        Assert.Equal(2, sheet.Headings.Count);
        Assert.Equal(300, sheet.Headings[0].Box.Width);
        Assert.Equal([(0.0, 30.0), (0, 510), (100, 30), (200, 270)], new[] { 0, 4, 5, 12 }.Select(i => (sheet.Cells[i].X, sheet.Cells[i].Y)));
    }

    [Fact]
    public void S24150_where_the_columns_do_not_fit_across_short_groups_stand_under_one_another_and_only_then_the_page_grows()
    {
        var sheet = Lay(330, 1000, (IconGroup.Own, 1), (IconGroup.Drives, 5), (IconGroup.Wifi, 1));
        Assert.Equal([(0.0, 0.0), (0, 166), (188, 0)], sheet.Headings.Select(h => (h.Box.X, h.Box.Y)));
        Assert.Equal(796, sheet.Height);

        // Room for one column: every group in it, taller than what is in sight.
        sheet = Lay(150, 300, (IconGroup.Own, 1), (IconGroup.Drives, 5), (IconGroup.Wifi, 1));
        Assert.All(sheet.Cells, c => Assert.Equal(0, c.X));
        Assert.Equal(962, sheet.Height);
    }

    [Fact]
    public void S24150_a_group_far_taller_than_what_is_in_sight_is_read_across()
    {
        var sheet = Lay(300, 300, (IconGroup.Desktop, 18));
        Assert.Equal([(0.0, 30.0), (100, 30), (200, 30), (0, 150)], sheet.Cells.Take(4).Select(c => (c.X, c.Y)));
        Assert.Equal(750, sheet.Height);

        // Only a little taller it is read down, as every other.
        Assert.Equal((0.0, 150.0), (Lay(300, 300, (IconGroup.Desktop, 12)).Cells[1].X, Lay(300, 300, (IconGroup.Desktop, 12)).Cells[1].Y));
        Assert.Equal(0, Lay(300, 300).Height);
    }

    [Fact]
    public void S24150_no_two_boxes_meet_and_none_stands_past_the_page_whatever_the_groups_and_the_layouts_box()
    {
        IconGroup[] kinds = [IconGroup.Desktop, IconGroup.Own, IconGroup.Drives, IconGroup.Devices, IconGroup.System, IconGroup.QuickSettings, IconGroup.Wifi, IconGroup.Adapters];
        foreach (var box in new SizeDip[] { new(80, 100), new(200, 60), new(130, 130) })
        {
            foreach (var page in new[] { 0.0, 420, 735, 1500 })
            {
                for (var width = 60.0; width < 3200; width += 197)
                {
                    List<IconGroup> groups = [.. kinds.SelectMany((g, i) => Enumerable.Repeat(g, 1 + (i * 7 % 13)))];
                    var sheet = IconOffers.Lay(groups, width, page, box, 30, _ => 150);
                    Assert.Equal(kinds, sheet.Headings.Select(h => h.Group));
                    DipRect[] all = [.. sheet.Cells, .. sheet.Headings.Select(h => h.Box)];
                    Assert.All(all, b => Assert.True(b.X >= 0 && b.Right <= Math.Max(width, box.Width) + 0.01 && b.Bottom <= sheet.Height + 0.01, $"{b} on {width}"));
                    for (var i = 0; i < all.Length; i++)
                    {
                        for (var j = i + 1; j < all.Length; j++)
                        {
                            Assert.False(all[i].X < all[j].Right - 0.01 && all[j].X < all[i].Right - 0.01 && all[i].Y < all[j].Bottom - 0.01 && all[j].Y < all[i].Bottom - 0.01, $"{all[i]} over {all[j]}");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S24027_the_arrows_go_to_the_nearest_icon_that_way_across_the_groups()
    {
        // Own over five drives, one network beside them.
        var sheet = Lay(330, 1000, (IconGroup.Own, 1), (IconGroup.Drives, 5), (IconGroup.Wifi, 1));
        Assert.Equal(1, sheet.Beside(0, down: true));
        Assert.Equal(0, sheet.Beside(1, down: false));
        Assert.Equal((5, 0, 6), (sheet.Beside(5, down: true), sheet.Beside(0, down: false), sheet.Beside(6, down: true)));
        Assert.Equal((6, 0), (sheet.Across(0, right: true), sheet.Across(6, right: false)));
        Assert.Equal((3, 6), (sheet.Across(3, right: true), sheet.Across(6, right: true)));

        // Within a group of several columns: the icon level with it in the next one.
        sheet = Lay(900, 760, (IconGroup.QuickSettings, 13), (IconGroup.Wifi, 1));
        Assert.Equal((7, 12, 7), (sheet.Across(2, right: true), sheet.Across(7, right: true), sheet.Across(12, right: false)));
        Assert.Equal(13, sheet.Across(10, right: true));
    }

    [Fact]
    public void S24042_a_switch_of_layout_keeps_the_row_at_the_top_and_comes_back_to_it()
    {
        IconGroup[] groups = [IconGroup.Own, .. Enumerable.Repeat(IconGroup.Drives, 80), .. Enumerable.Repeat(IconGroup.Wifi, 5)];
        var below = IconOffers.Lay(groups, 1000, 400, new SizeDip(80, 100), 30, _ => 150);
        var beside = IconOffers.Lay(groups, 1000, 400, new SizeDip(200, 60), 30, _ => 150);

        // Nothing scrolled: the top stays the top.
        Assert.Null(below.TopAt(0));
        Assert.Equal(0, beside.RowOf(null));

        // A row cut by the well's top is the one in sight; its row in the other layout holds the same icon.
        var offset = below.Cells[40].Y + 40;
        var top = below.TopAt(offset)!.Value;
        Assert.Equal(below.Cells.Where(c => c.Bottom > offset).Min(c => c.Y), below.Cells[top].Y);
        Assert.Equal(below.Cells[top].Y, below.RowOf(top));
        Assert.Equal(beside.Cells[top].Y, beside.RowOf(top));

        // A group's first row comes with its own heading; past the last icon there is none.
        Assert.Equal(beside.Headings[1].Box.Y, beside.RowOf(1));
        Assert.Null(below.TopAt(below.Height + 1));
    }
}
