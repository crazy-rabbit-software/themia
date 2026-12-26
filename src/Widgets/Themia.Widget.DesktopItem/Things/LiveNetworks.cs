using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-23220] A network: the host's read of them, and while it is connected the network samples the adapters' list reads ([S-23772]), the
/// last minute of its adapter where its tile draws it.
/// </summary>
internal abstract class LiveNetwork(IWidgetHost host) : LiveThing(host)
{
    /// <summary>[S-23772] A made-up network's traffic now, and its last minute: a download that begins, ends and begins again.</summary>
    internal static readonly InterfaceRate SampleRate = DeskThings.SampleRead(DeskReading.Network).Network!.Interfaces[0];

    internal static readonly ItemGraph SampleCourse = DeskThings.SampleRead(DeskReading.Network) is var read ? DeskThingTile.Course(read.Points, read.Added) : ItemGraph.Empty;

    private readonly WatchSlot<ThroughputSample?> _traffic = new();

    /// <summary>The last minute of the adapter whose traffic the tile draws, and which that is.</summary>
    private (string Id, ISeriesWatch Watch)? _course;

    protected override void Begin(Ticker ticker) => Hold(Host.Networks.Watch(ticker, Changed));

    /// <summary>What the network's adapter moves now; a preview's a made-up one's, never this PC's.</summary>
    protected InterfaceRate? Rate => !Host.ShowsThisPc ? SampleRate
        : _traffic.HasValue && _traffic.Value is { } sample && DeskThings.AdapterOf(Thing, Host.Networks.Last) is { } id
            && sample.Interfaces.FirstOrDefault(i => string.Equals(i.Id, id, StringComparison.OrdinalIgnoreCase)) is { Id: not null } mine ? mine : null;

    /// <summary><paramref name="face"/> with what it moves now, and its last minute where its tile draws it.</summary>
    protected DeskThingFace Moving(Locale locale, DeskThingFace face)
    {
        var moving = DeskThings.Moving(locale, face, Rate);
        return moving.Shows is GraphTile graph ? moving with { Shows = graph with { Course = Course } } : moving;
    }

    public override void Follow(DeskThingFace? face, bool row)
    {
        var here = face?.State == DeskThingState.Here;
        _traffic.HoldWhile(Host.System, Sources.Network, here, _ => Changed());

        var id = here && !row && face?.Shows is GraphTile && Rate is { } rate ? rate.Id : null;
        if (id == _course?.Id)
        {
            return;
        }

        _course?.Watch.Dispose();

        // The snapshot's own watch draws: the series has its point by then.
        _course = id is not null && Host.System is { } hub ? (id, hub.WatchSeries(new SeriesInterest(FeedKey.Create(SystemSource.Network), id), static _ => { })) : null;
    }

    /// <summary>The adapter's newest updates, its uploads on its downloads in the second shade, as the adapters' list draws it.</summary>
    private ItemGraph Course => !Host.ShowsThisPc ? SampleCourse
        : _course is { } course ? DeskThingTile.Course(course.Watch.History(DeskThingTile.GraphSlots), course.Watch.Added) : ItemGraph.Empty;

    public override void Dispose()
    {
        _traffic.Release();
        _course?.Watch.Dispose();
        _course = null;
        base.Dispose();
    }
}

/// <summary>[S-23220] A saved Wi-Fi network: opened alone it connects where it can ([S-23222]).</summary>
internal sealed class LiveWifi(IWidgetHost host) : LiveNetwork(host)
{
    public override DeskThingFace Face(Locale locale) => Moving(locale, DeskThings.Wifi(locale, Thing, Host.Networks.Last));

    public override IReadOnlyList<FileCommand> Commands => DeskThings.CanConnect(Thing.Id, Host.Networks.Last) ? [FileCommand.Connect]
        : DeskThings.CanDisconnect(Thing.Id, Host.Networks.Last) ? [FileCommand.Disconnect] : [];

    public override void Run(FileCommand command)
    {
        switch (command)
        {
            case FileCommand.Connect:
                _ = Host.Networks.ConnectAsync(Thing.Id);
                break;
            case FileCommand.Disconnect:
                _ = Host.Networks.DisconnectAsync(Thing.Id);
                break;
            default:
                base.Run(command);
                break;
        }
    }

    public override bool Open()
    {
        if (!DeskThings.CanConnect(Thing.Id, Host.Networks.Last))
        {
            return false;
        }

        Run(FileCommand.Connect);
        return true;
    }
}

/// <summary>[S-23220] A network adapter: Ethernet, a VPN, Wi-Fi as a whole.</summary>
internal sealed class LiveAdapter(IWidgetHost host) : LiveNetwork(host)
{
    public override DeskThingFace Face(Locale locale) => Moving(locale, DeskThings.Adapter(locale, Thing, Host.Networks.Last));
}
