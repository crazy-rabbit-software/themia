using Themia.App.Services;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Widget.Disk;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1820] Disk activity, the reading as an item, with its graph or without ([S-6271]); the drive's watch is the SDK's <see cref="DiskPart"/>.</summary>
internal sealed class DiskMeter(IWidgetHost host) : DiskPart(host)
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <summary>[S-11953] The card is its drive on the view's links: it publishes it and lights for it.</summary>
    public override LinkTopic<DriveLink>? Drive => LinkTopics.HoveredDrive;

    public override WidgetId Kind => new WidgetId("disk");

    public override MeterLook Look(WidgetConfig config) => Look((config as DiskConfig)?.Style ?? DiskStyle.Number);

    /// <summary>[S-6271] The drawing a style is.</summary>
    internal static MeterLook Look(DiskStyle style) => style switch
    {
        DiskStyle.GraphBehind => MeterLook.GraphBehind,
        DiskStyle.GraphBelow => MeterLook.GraphUnder,
        _ => MeterLook.Item,
    };

    /// <summary>[S-20104] The writes' part of the total: its graph draws the reads and the writes in two shades.</summary>
    public override double GraphSecond(SeriesPoint point) => point.Second;

    /// <summary>
    /// [S-17190] [S-18902] Its reads and writes apart ("R 1.2 MB/s · W 340 KB/s", short so both rates stand in an item of the gallery's 270),
    /// from the snapshot the reading comes from; [S-15167] before a rate, why there is none yet (WR-10).
    /// </summary>
    public override string Detail(MeterReading reading)
        => Rates is { } rates ? DiskTexts.Values(rates) : DiskWaiting.Why(reading);
}

/// <summary>[S-18902] The disk items' texts (WR-77): the drive in the title's brackets, the rates as the values under it.</summary>
internal static class DiskTexts
{
    /// <summary>"R 1.2 MB/s · W 340 KB/s": both rates, the reads first.</summary>
    public static string Values(DiskRates rates)
        => ReadingTexts.Values(Rate(DiskSide.Read, rates), Rate(DiskSide.Write, rates));

    /// <summary>"R 1.2 MB/s" or "W 340 KB/s": one side's rate after its letter.</summary>
    public static string Rate(DiskSide side, DiskRates rates)
        => side == DiskSide.Read
            ? DiskStr.Styles_Disk_Read.Format(("rate", Formatting.Rate(rates.Read)))
            : DiskStr.Styles_Disk_Write.Format(("rate", Formatting.Rate(rates.Write)));

    /// <summary>
    /// The drive as Windows writes it ("C:") for the title's brackets, the one the config names or the system's; every drive
    /// together "All drives".
    /// </summary>
    public static string Thing(Locale locale, DiskScope scope, string root)
        => scope == DiskScope.AllDrives ? Strings.Get(locale, Str.WidgetsB_Disk_AllDrives) : DiskRules.Instance(root);
}

/// <summary>
/// [S-15167] Why a disk item has no rate yet (WR-10: the item keeps its title over a line saying why, never its title alone):
/// a reading the hub could not take says its own reason (a drive it does not list); one not taken yet (the counters' first
/// collection, the hub's first read) says it is loading, as the other kinds' waiting lines do.
/// </summary>
internal static class DiskWaiting
{
    /// <summary>The line for <paramref name="reading"/> without a rate; empty for one that has its reading.</summary>
    public static string Why(MeterReading reading)
        => reading.Available ? string.Empty : reading.Reason ?? Str.Common_Loading.Text();
}
