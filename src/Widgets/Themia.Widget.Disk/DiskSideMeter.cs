using Themia.App.Services;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1165] Which of a drive's two rates a widget shows alone.</summary>
public enum DiskSide
{
    /// <summary>The reads (<c>diskRead</c>).</summary>
    Read = 0,

    /// <summary>The writes (<c>diskWrite</c>).</summary>
    Write = 1,
}

/// <summary>
/// [S-1165] The drive's reads or its writes alone (owner, 2026-12-08: "there should be separate widgets as well for upload,
/// download, read and write"): one item, the disk glyph, "Read (C:)" or "Write (C:)" over the other side's rate, its own rate at the end,
/// no bar; its graph is that rate out of the disk series' points ([S-15166]). The drive's watch is the SDK's <see cref="DiskPart"/>.
/// </summary>
internal sealed class DiskSideMeter(IWidgetHost host, DiskSide side) : DiskPart(host)
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <summary>[S-11953] The card is its drive on the view's links: it publishes it and lights for it.</summary>
    public override LinkTopic<DriveLink>? Drive => LinkTopics.HoveredDrive;

    public override WidgetId Kind => new(side == DiskSide.Read ? "diskRead" : "diskWrite");

    public override MeterLook Look(WidgetConfig config) => Look((config as DiskSideConfig)?.Style ?? DiskRateStyle.Number);

    /// <summary>[S-1165] The drawing a style is: the item, with its graph behind it or under it.</summary>
    internal static MeterLook Look(DiskRateStyle style) => style switch
    {
        DiskRateStyle.GraphBehind => MeterLook.GraphBehind,
        DiskRateStyle.GraphBelow => MeterLook.GraphUnder,
        _ => MeterLook.Item,
    };

    /// <summary>[S-1165] "Read" or "Write": the rate's name as its item's title.</summary>
    public override string ReadingName => (side == DiskSide.Read ? Str.Details_Disk_Read : Str.Details_Disk_Write).Text();

    /// <summary>
    /// [S-1165] [S-18902] The other side's rate ("W 340 KB/s" under Read: its drive is the title's, WR-77); [S-15167] before its
    /// rate, why there is none yet (WR-10).
    /// </summary>
    public override string Detail(MeterReading reading)
        => reading.Available && Rates is { } rates ? DiskTexts.Rate(side == DiskSide.Read ? DiskSide.Write : DiskSide.Read, rates) : DiskWaiting.Why(reading with { Available = false });

    /// <summary>[S-1165] One item: its own rate at the end ("--" before one), never the total the series' reading writes.</summary>
    public override IReadOnlyList<Item> Items(MeterReading reading, ColourRole role)
        => base.Items(reading.Available ? reading with { Primary = Own(Rates) } : reading, role);

    /// <summary>[S-1165] The side's rate written as a rate; "--" without one.</summary>
    internal string Own(DiskRates? rates)
        => rates is { } r ? Formatting.Rate(side == DiskSide.Read ? r.Read : r.Write) : "--";

    /// <summary>
    /// [S-15166] A point is the total (first) and the writes (second): the reads are the one less the other (never under 0),
    /// the writes the second; a point without its second is a gap.
    /// </summary>
    public override double GraphValue(SeriesPoint point) => Of(side, point);

    /// <summary>[S-15166] A moment pointed at reads the side's own rate then.</summary>
    public override string? ValueAt(SeriesPoint point) => Of(side, point) is var value && double.IsFinite(value) ? Formatting.Rate(value) : null;

    /// <summary>[S-15166] <paramref name="side"/>'s rate in <paramref name="point"/>, NaN for none.</summary>
    internal static double Of(DiskSide side, SeriesPoint point)
    {
        if (!double.IsFinite(point.Second))
        {
            return double.NaN;
        }

        var write = Math.Max(0, point.Second);
        return side == DiskSide.Write ? write : double.IsFinite(point.First) ? Math.Max(0, point.First - write) : double.NaN;
    }
}
