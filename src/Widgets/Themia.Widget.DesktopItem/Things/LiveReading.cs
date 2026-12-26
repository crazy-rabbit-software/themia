using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-24065] [S-24066] A reading of this PC: the hub's feed of it and, where it draws its last minute, the series, both the ones its widget reads. A
/// picture of an icon (Add icon's page) shows a made-up PC's, so opening the page starts no reading and sends no probe.
/// </summary>
internal sealed class LiveReading(IWidgetHost host) : LiveThing(host)
{
    private Func<DeskReadingRead>? _last;
    private ISeriesWatch? _series;

    protected override void Begin(Ticker ticker)
    {
        if (Host.IsPreview || Host.System is not { } hub || DeskThings.ReadingOf(Thing.Id) is not { } reading)
        {
            return;
        }

        // The series first: it has its point by the time the feed's own watch draws.
        if (DeskThings.ReadingWants(Thing).Series is [var series, ..])
        {
            Hold(_series = hub.WatchSeries(series, static _ => { }));
        }

        _last = reading switch
        {
            DeskReading.Cpu => Of(hub, Sources.Cpu, v => new(true) { Cpu = v }),
            DeskReading.Memory => Of(hub, Sources.Memory, v => new(true) { Memory = v }),
            DeskReading.Gpu or DeskReading.GpuTemperature => Of(hub, Sources.Gpu, v => new(true) { Gpu = v }),
            DeskReading.Network => Of(hub, Sources.Network, v => new(true) { Network = v }),
            DeskReading.Battery => Of(hub, Sources.Battery, v => new(true) { Battery = v }),
            DeskReading.CpuTemperature => Of(hub, Sources.Processor, v => new(true) { Processor = v }),
            DeskReading.Ping => Of(hub, Sources.Ping, v => new(true) { Ping = v }, DeskThings.PingHost(Thing)),
            _ => throw new InvalidOperationException($"no source for {reading}"),
        };
    }

    private Func<DeskReadingRead> Of<T>(ISystemFeeds hub, SourceId<T> source, Func<T, DeskReadingRead> read, string? target = null)
    {
        var watch = hub.Watch(source, _ => Changed(), target);
        Hold(watch);
        return () => watch.HasValue ? read(watch.Value) : DeskReadingRead.None;
    }

    public override DeskThingFace Face(Locale locale)
    {
        if (Host.IsPreview || !Host.ShowsThisPc)
        {
            return DeskThings.Reading(locale, Thing, DeskThings.ReadingOf(Thing.Id) is { } reading ? DeskThings.SampleRead(reading) : DeskReadingRead.None);
        }

        var read = _last?.Invoke() ?? DeskReadingRead.None;
        return DeskThings.Reading(locale, Thing, _series is { } series ? read with { Points = series.History(DeskThingTile.GraphSlots), Added = series.Added } : read);
    }
}
