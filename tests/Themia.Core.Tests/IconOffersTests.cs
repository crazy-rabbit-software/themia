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

    private static IReadOnlyList<IconOffer> Offers(Arrangement? layout = null, NetworkLinksSnapshot? networks = null)
        => IconOffers.ThisPc(Locale.En, "Shortcut", Drives, Paired, new DeviceBatterySnapshot(DeviceBatteryStatus.Ok, []), networks ?? Networks, layout);

    [Fact]
    public void S23460_a_shortcut_then_this_pcs_drives_devices_networks_and_adapters_each_group_together()
    {
        var offers = Offers();

        Assert.Equal(["Shortcut", "Windows (C:)", "Photos (E:)", "Headphones", "Home", "Office", "Ethernet"], offers.Select(o => o.Name));
        Assert.Equal([IconGroup.Own, IconGroup.Drives, IconGroup.Drives, IconGroup.Devices, IconGroup.Wifi, IconGroup.Wifi, IconGroup.Adapters], offers.Select(o => o.Group));
        Assert.True(offers[0].Waits);
        Assert.All(offers.Skip(1), o => Assert.True(o.Thing!.Chosen));
        Assert.All(offers, o => Assert.False(o.Placed));
    }

    [Fact]
    public void S23460_a_feed_not_read_yet_offers_nothing_and_the_shortcut_is_always_there()
    {
        var bare = IconOffers.ThisPc(Locale.En, "Shortcut", [], BluetoothSnapshot.Of(BluetoothStatus.Loading), DeviceBatterySnapshot.Loading, NetworkLinksSnapshot.Of(NetworkLinksStatus.Loading), null);
        Assert.Equal("Shortcut", Assert.Single(bare).Name);
    }

    [Fact]
    public void S23460_an_offers_key_is_the_same_at_every_read_usable_as_an_icons_id_and_says_no_name()
    {
        var offers = Offers();

        Assert.Equal(offers.Select(o => o.Key), Offers().Select(o => o.Key));
        Assert.Equal(offers.Count, offers.Select(o => o.Key).Distinct(DesktopItemKeys.Comparer).Count());
        Assert.All(offers, o => Assert.True(DesktopItemKeys.IsOwn(o.Key) && DesktopItemKeys.IsOwnId(o.Key[DesktopItemKeys.OwnPrefix.Length..])));
        Assert.All(offers.Skip(1), o => Assert.DoesNotContain(o.Thing!.Id, o.Key, StringComparison.OrdinalIgnoreCase));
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

        Assert.Equal(["Photos (E:)"], IconOffers.Matching(offers, "PHOTOS").Select(o => o.Name));
        Assert.Equal(["Home", "Office"], IconOffers.Matching(offers, " networks  wi-fi ").Select(o => o.Name));
        Assert.Same(offers, IconOffers.Matching(offers, "   "));
        Assert.Empty(IconOffers.Matching(offers, "zebra"));
    }

    [Fact]
    public void S23462_each_group_stands_in_rows_of_its_own_under_its_heading()
    {
        var box = new SizeDip(100, 120);
        IconGroup[] groups = [IconGroup.Own, IconGroup.Drives, IconGroup.Drives, IconGroup.Drives, IconGroup.Drives, IconGroup.Wifi];
        var sheet = IconOffers.Lay(groups, 300, box, 30);

        Assert.Equal([(IconGroup.Own, 0.0), (IconGroup.Drives, 150.0), (IconGroup.Wifi, 420.0)], sheet.Headings.Select(h => (h.Group, h.Box.Y)));
        Assert.Equal([(0.0, 30.0), (0, 180), (100, 180), (200, 180), (0, 300), (0, 450)], sheet.Cells.Select(c => (c.X, c.Y)));
        Assert.Equal(570, sheet.Height);
    }

    [Fact]
    public void S13707_the_desktops_items_stand_box_against_box_with_no_heading()
    {
        var sheet = IconOffers.Lay(Enumerable.Repeat(IconGroup.Desktop, 7).ToList(), 300, new SizeDip(100, 120), 30);

        Assert.Empty(sheet.Headings);
        Assert.Equal(new DipRect(200, 0, 100, 120), sheet.Cells[2]);
        Assert.Equal(new DipRect(0, 120, 100, 120), sheet.Cells[3]);
        Assert.Equal(new DipRect(0, 240, 100, 120), sheet.Cells[6]);
        Assert.Equal(360, sheet.Height);
        Assert.Equal(0, IconOffers.Lay([], 300, new SizeDip(100, 120), 30).Height);
    }

    [Fact]
    public void S23462_up_and_down_go_to_the_nearest_icon_of_the_next_row_over_a_heading()
    {
        IconGroup[] groups = [IconGroup.Own, IconGroup.Drives, IconGroup.Drives, IconGroup.Drives, IconGroup.Drives, IconGroup.Wifi];
        var sheet = IconOffers.Lay(groups, 300, new SizeDip(100, 120), 30);

        Assert.Equal(1, sheet.Beside(0, down: true));
        Assert.Equal(4, sheet.Beside(3, down: true));
        Assert.Equal(5, sheet.Beside(4, down: true));
        Assert.Equal(5, sheet.Beside(5, down: true));
        Assert.Equal(0, sheet.Beside(2, down: false));
        Assert.Equal(0, sheet.Beside(0, down: false));
    }

    [Fact]
    public void S24042_a_switch_of_layout_keeps_the_row_at_the_top_and_comes_back_to_it()
    {
        IconGroup[] groups = [IconGroup.Own, .. Enumerable.Repeat(IconGroup.Drives, 40), .. Enumerable.Repeat(IconGroup.Wifi, 5)];
        var below = IconOffers.Lay(groups, 1000, new SizeDip(80, 100), 30);
        var beside = IconOffers.Lay(groups, 1000, new SizeDip(200, 60), 30);

        // Nothing scrolled: the top stays the top.
        Assert.Null(below.TopAt(0));
        Assert.Equal(0, beside.RowOf(null));

        // A row cut by the well's top is the one in sight; its row in the other layout holds the same icon.
        var top = below.TopAt(below.Cells[13].Y + 40)!.Value;
        Assert.Equal(below.Cells[13].Y, below.Cells[top].Y);
        Assert.Equal(beside.Cells[top].Y, beside.RowOf(top));
        Assert.Equal(below.Cells[13].Y, below.RowOf(top));

        // A group's first row comes with its heading; past the last icon there is none.
        Assert.Equal(beside.Headings[2].Box.Y, beside.RowOf(41));
        Assert.Null(below.TopAt(below.Height + 1));
    }
}
