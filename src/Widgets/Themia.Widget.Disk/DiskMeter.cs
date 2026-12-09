using Themia.App.Services;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Widget.Disk;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1820] Disk activity, the reading alone: the rate at 28, or over reads and writes as two bars ([S-6271]); the drive's watch is the SDK's <see cref="DiskPart"/>.</summary>
internal sealed class DiskMeter(IWidgetHost host) : DiskPart(host)
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <summary>[S-11953] The card is its drive on the view's links: it publishes it and lights for it.</summary>
    public override LinkTopic<DriveLink>? Drive => LinkTopics.HoveredDrive;

    public override WidgetId Kind => new WidgetId("disk");

    public override MeterLook Look(WidgetConfig config) => Look((config as DiskConfig)?.Style ?? DiskStyle.Number);

    /// <summary>[S-6271] The drawing a style is: the bars are rows under the rate.</summary>
    internal static MeterLook Look(DiskStyle style) => style switch
    {
        DiskStyle.Bars => MeterLook.Rows,
        DiskStyle.GraphBehind => MeterLook.GraphBehind,
        DiskStyle.GraphBelow => MeterLook.GraphUnder,
        _ => MeterLook.Item,
    };

    /// <summary>
    /// [S-17190] Its reads and writes apart ("R 1.2 MB/s · W 340 KB/s", short so both rates stand in an item of the gallery's 270),
    /// from the snapshot the reading comes from; [S-15167] before a rate, why there is none yet (WR-10).
    /// </summary>
    public override string Detail(MeterReading reading)
        => Rates is { } rates
            ? DiskStr.Styles_Disk_ReadWrite.Format(("read", Formatting.Rate(rates.Read)), ("write", Formatting.Rate(rates.Write)))
            : DiskWaiting.Why(reading);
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
