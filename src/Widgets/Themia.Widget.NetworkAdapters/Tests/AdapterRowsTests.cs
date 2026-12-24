using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.NetworkAdapters.Tests;

/// <summary>[S-22170]..[S-22174] What an adapter says in each item size, the order and the first place, the table's columns, the graph's course.</summary>
public sealed class AdapterRowsTests
{
    private const double Mb = 1024 * 1024;
    private const string Address = "192.168.1.42";

    private static readonly InterfaceRate Wifi = new("{W}", "Wi-Fi", 3.4 * Mb, 0.28 * Mb, 2_861L << 20, 318L << 20, AdapterMedium.Wireless, LinkBitsPerSecond: 1_201_000_000);
    private static readonly InterfaceRate Vpn = new("{V}", "Work VPN", 42 * 1024, 6 * 1024, 0, 0);
    private static readonly InterfaceRate Resting = new("{E}", "Ethernet", 100, 0, 0, 0, AdapterMedium.Ethernet, LinkBitsPerSecond: 10_000_000_000);

    private static string[] Texts(ItemLine? line) => [.. (line?.Left ?? []).Select(f => f.Text)];

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S22170_a_larger_item_says_more_in_the_formatters_words(Locale locale)
    {
        var down = MeterWord.Of(MeterWords.Rate(locale, Wifi.Down));
        var up = Strings.Format(locale, Str.Details_Network_UpRate, ("rate", MeterWords.Rate(locale, Wifi.Up)));
        var link = NetworkAdaptersStr.NetworkAdapters_Row_Link.Format(locale, ("speed", NetworkDetailRules.LinkSpeed(locale, Wifi.LinkBitsPerSecond)));

        var compact = AdapterRows.Of(locale, Wifi, Address, ItemStyle.ColumnList);
        Assert.Equal((null, null, null), (compact.Lines!.Also, compact.Lines.Second, compact.Lines.Third));

        var dense = AdapterRows.Of(locale, Wifi, Address, ItemStyle.DenseList);
        Assert.Equal([$"{Address} · {link}", Address], Texts(dense.Lines!.Second));
        Assert.Equal((up, up.Replace(MeterWords.Rate(locale, Wifi.Up), MeterWords.RateHeld(locale), StringComparison.Ordinal)), (dense.Lines.Second!.Right!.Text, dense.Lines.Second.Right.Hold));

        var regular = AdapterRows.Of(locale, Wifi, Address, ItemStyle.List);
        Assert.Equal([Address], Texts(regular.Lines!.Second));
        Assert.Equal(up, regular.Lines.Second!.Right!.Text);
        Assert.Equal(link, Texts(regular.Lines.Third)[^1]);
        Assert.All(new[] { compact, dense, regular }, i =>
        {
            Assert.Equal((down.Value, down.Unit, Glyphs.TrendDown, MeterWords.RateHeld(locale)), (i.End!.Value, i.End.Unit, i.End.Arrow, i.End.Hold));
            Assert.Null(i.Lead);
            Assert.Null(i.Bar);
        });
    }

    [Fact]
    public void S22171_the_links_share_is_said_from_one_percent_and_the_session_long_only_in_a_wide_item()
    {
        Assert.Equal("2% in use", AdapterRows.InUse(Locale.En, Wifi));
        Assert.Null(AdapterRows.InUse(Locale.En, Vpn));
        Assert.Null(AdapterRows.InUse(Locale.En, Resting));
        Assert.Equal(["1.2 Gbps link · 2% in use", "1.2 Gbps link"], Texts(AdapterRows.Of(Locale.En, Wifi, Address, ItemStyle.List).Lines!.Third));

        Assert.Equal("↓ 2.8 GB ↑ 318 MB", AdapterRows.Session(Locale.En, Wifi, roomy: false));
        Assert.Equal("↓ 2.8 GB ↑ 318 MB this session", AdapterRows.Session(Locale.En, Wifi, roomy: true));
        Assert.Null(AdapterRows.Session(Locale.En, Vpn, roomy: true));
    }

    [Fact]
    public void S22170_nothing_moving_is_idle_and_no_upload_what_an_adapter_has_not_leaves_no_trace()
    {
        foreach (var style in new[] { ItemStyle.ColumnList, ItemStyle.DenseList, ItemStyle.List })
        {
            var idle = AdapterRows.Of(Locale.En, Resting, Address, style);
            Assert.Equal((ItemEndKind.Text, "Idle", true, ColourRole.TextSecondary, null), (idle.End!.Kind, idle.End.Value, idle.End.Large, idle.End.Role, idle.End.Arrow));
            Assert.Equal((ItemEndKind.Reading, "Idle"), (AdapterRows.Of(Locale.En, Resting, Address, style, ItemRows.Slim).End!.Kind, AdapterRows.Of(Locale.En, Resting, Address, style, ItemRows.Slim).End!.Value));
            Assert.Null(idle.Lines!.Second?.Right);
        }

        Assert.Equal(["10 Gbps link"], Texts(AdapterRows.Of(Locale.En, Resting, null, ItemStyle.DenseList).Lines!.Second));
        Assert.Equal([Address], Texts(AdapterRows.Of(Locale.En, Vpn, Address, ItemStyle.DenseList).Lines!.Second));
        Assert.True(AdapterRows.Of(Locale.En, Resting with { LinkBitsPerSecond = 0 }, null, ItemStyle.DenseList).Lines!.Second!.IsEmpty);
    }

    [Fact]
    public void S22172_the_busiest_first_the_idle_last_by_name()
        => Assert.Equal(["{W}", "{V}", "{A}", "{E}"], AdapterRows.BusiestFirst([Resting, new("{A}", "Dock", 300, 0, 0, 0), Vpn, Wifi]).Select(a => a.Id));

    [Fact]
    public void S22172_the_first_place_changes_only_after_five_seconds_without_a_break_or_when_it_is_gone()
    {
        var place = new FirstPlace();
        string First(double second, params InterfaceRate[] ranked) => place.Hold(ranked, TimeSpan.FromSeconds(second))[0].Id;

        Assert.Equal("{W}", First(0, Wifi, Vpn));
        Assert.Equal("{W}", First(10, Vpn, Wifi));
        Assert.Equal("{W}", First(14, Vpn, Wifi));

        // The first one leads again: the other starts anew.
        Assert.Equal("{W}", First(15, Wifi, Vpn));
        Assert.Equal("{W}", First(16, Vpn, Wifi));
        Assert.Equal("{W}", First(20, Vpn, Wifi));
        Assert.Equal("{V}", First(21, Vpn, Wifi));

        Assert.Equal("{W}", First(22, Wifi));
        Assert.Empty(place.Hold([], TimeSpan.FromSeconds(23)));
        Assert.Equal("{V}", First(24, Vpn, Wifi));
    }

    [Fact]
    public void S22173_a_tables_columns_the_rates_keep_their_width_the_download_without_its_arrow()
    {
        var fields = AdapterRows.Fields(Locale.En);
        Assert.Equal(["Adapter", "Download", "Upload", "Local address", "Link speed", "Received", "Sent"], fields.Select(f => f.Title));
        var cells = AdapterRows.Of(Locale.En, Wifi, Address, ItemStyle.Table).Cells;
        Assert.Equal(fields.Count(f => f.Cell >= 0), cells.Count);
        Assert.Equal([MeterWords.Rate(Locale.En, Wifi.Up), Address, "1.2 Gbps", "2.8 GB", "318 MB"], cells.Select(c => c.Text));
        Assert.Null(AdapterRows.Of(Locale.En, Wifi, Address, ItemStyle.Table).End!.Arrow);
        Assert.Equal(2, fields.Count(f => f.Hold == MeterWords.RateHeld(Locale.En)));

        // A name gives way to the download, the one figure a narrow table says.
        var narrow = ItemTable.Choose([.. fields.Select(f => (f, f.Part == ItemPart.Title ? 300 : 60.0))], f => fields.ToList().IndexOf(f), 160 - 24, lead: false);
        Assert.Equal([ItemPart.Title, ItemPart.End], narrow.Select(c => c.Part));
        Assert.Equal(["", "", "10 Gbps", "", ""], AdapterRows.Of(Locale.En, Resting, null, ItemStyle.Table).Cells.Select(c => c.Text));
    }

    [Fact]
    public void S22173_every_config_offers_the_same_list_of_kinds_and_not_a_copy_of_it()
        => Assert.Same(((IItemListLayout)new NetworkAdaptersConfig()).Kinds, ((IItemListLayout)new NetworkAdaptersConfig()).Kinds);

    [Fact]
    public void S22174_the_course_stacks_the_uploads_on_the_downloads()
    {
        var (total, up) = AdapterCourse.Of([new SeriesPoint(3, 1), new SeriesPoint(4)]);
        Assert.Equal([4.0, 4.0], total);
        Assert.Equal([1.0, double.NaN], up);
    }
}
