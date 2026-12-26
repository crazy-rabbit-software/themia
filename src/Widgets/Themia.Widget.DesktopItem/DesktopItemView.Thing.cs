using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-21760]..[S-21763] An own icon that stands for a live thing (a drive, a device, a network): the feed of its kind, watched while the
/// icon is on a view that is shown and at the cadence of the same thing's card, and the face it draws from that feed's last
/// record (<see cref="DeskThings"/>). Everything else about it is an own icon's.
/// </summary>
internal sealed partial class DesktopItemView
{
    private readonly List<IDisposable> _thingWatches = [];

    /// <summary>What the watches are of: another kind is another feed.</summary>
    private (DeskThingKind Kind, bool Chosen)? _watched;

    /// <summary>What the icon draws of its thing; null for any other icon.</summary>
    private DeskThingFace? _face;

    /// <summary>Which thing <see cref="_face"/> is of: another's is never kept for this one.</summary>
    private (DeskThingKind Kind, string Id)? _faceOf;

    /// <summary>A preview's face in place of the feed's: a render never shows this PC's drives and devices.</summary>
    private DeskThingFace? _heldFace;

    /// <summary>[S-21762] Whether the thing is away: the icon says why.</summary>
    private bool Away => _face?.State == DeskThingState.Away;

    /// <summary>
    /// [S-21763] Hold the feed of the thing's kind while the icon stands for one, and let go of it otherwise. A device's icon
    /// that waits holds both feeds of devices, so its page has them to offer.
    /// </summary>
    private void WatchThing()
    {
        (DeskThingKind Kind, bool Chosen)? wanted = _attached && Own && !_fixture.On && _host.ShowsThisPc && _config.Thing is { } thing ? (thing.Kind, thing.Chosen) : null;
        if (wanted == _watched)
        {
            return;
        }

        foreach (var watch in _thingWatches)
        {
            watch.Dispose();
        }

        _thingWatches.Clear();
        _watched = wanted;
        WatchWork();
        if (wanted is not { } of || _ticker is not { } ticker)
        {
            return;
        }

        if (of.Kind == DeskThingKind.Drive)
        {
            _thingWatches.Add(_host.Drives.Watch(ticker, OnThingChanged));
        }

        if (of.Kind is DeskThingKind.Wifi or DeskThingKind.Adapter)
        {
            _thingWatches.Add(_host.Networks.Watch(ticker, OnThingChanged));
        }

        if (of.Kind == DeskThingKind.Bluetooth || (of.Kind == DeskThingKind.Battery && !of.Chosen))
        {
            _thingWatches.Add(_host.Bluetooth.Watch(ticker, signal: false, OnThingChanged));
        }

        if (of.Kind == DeskThingKind.Battery || (of.Kind == DeskThingKind.Bluetooth && !of.Chosen))
        {
            _thingWatches.Add(_host.DeviceBatteries.Watch(ticker, OnThingChanged));
        }
    }

    /// <summary>[S-23771] What every drive reads and writes, while the icon's own is there.</summary>
    private readonly WatchSlot<DiskSnapshot> _disks = new();

    /// <summary>[S-23772] What every adapter moves, while the icon's network is connected.</summary>
    private readonly WatchSlot<ThroughputSample?> _traffic = new();

    /// <summary>[S-23772] The last minute of the adapter whose traffic the tile draws, and which that is.</summary>
    private (string Id, ISeriesWatch Watch)? _course;

    /// <summary>
    /// [S-23771] [S-23772] Read the hub's own disk and network samples while the thing is there and drawn: the ones the drives' and the adapters'
    /// lists read, at their cadence. An icon whose thing is away, or that is on no view shown, reads none.
    /// </summary>
    private void WatchWork()
    {
        var here = _watched is not null && _face?.State == DeskThingState.Here;
        Hold(_disks, Sources.DiskActivity, here && !_look.IsRow && _face?.Picture.Drive is { Kind: not VolumeKind.Network });
        Hold(_traffic, Sources.Network, here && _config.Thing?.Kind is DeskThingKind.Wifi or DeskThingKind.Adapter);

        var id = here && !_look.IsRow && _face?.Shows is GraphTile && RateNow() is { } rate ? rate.Id : null;
        if (id == _course?.Id)
        {
            return;
        }

        _course?.Watch.Dispose();

        // The snapshot's own watch draws: the series has its point by then.
        _course = id is not null && _host.System is { } hub ? (id, hub.WatchSeries(new SeriesInterest(FeedKey.Create(SystemSource.Network), id), static _ => { })) : null;
    }

    private void Hold<T>(WatchSlot<T> slot, SourceId<T> source, bool wanted)
    {
        if (!wanted)
        {
            slot.Release();
        }
        else if (_host.System is { } hub)
        {
            slot.Hold(hub, source, _ => OnThingChanged());
        }
    }

    /// <summary>[S-23772] What the network's adapter moves now; a preview's a made-up one's, never this PC's.</summary>
    private InterfaceRate? RateNow()
    {
        if (_heldFace is not null || !_host.ShowsThisPc)
        {
            return SampleRate;
        }

        return _config.Thing is { } thing && _traffic.HasValue && _traffic.Value is { } sample && DeskThings.AdapterOf(thing, _host.Networks.Last) is { } id
            && sample.Interfaces.FirstOrDefault(i => string.Equals(i.Id, id, StringComparison.OrdinalIgnoreCase)) is { Id: not null } mine ? mine : null;
    }

    /// <summary>[S-23772] The adapter's last minute, its uploads on its downloads in the second shade, as the adapters' list draws it.</summary>
    private ItemGraph CourseNow()
    {
        if (_heldFace is not null || !_host.ShowsThisPc)
        {
            return DeskThingTile.Course(SampleCourse, SampleCourse.Count);
        }

        return _course is { } course ? DeskThingTile.Course(course.Watch.History(DeskThingTile.GraphSlots), course.Watch.Added) : ItemGraph.Empty;
    }

    /// <summary>The face now, from the feed's last record.</summary>
    private DeskThingFace? FaceNow()
    {
        if (!Own || _config.Thing is not { } thing)
        {
            return null;
        }

        var locale = Strings.Current;
        var face = _heldFace ?? thing.Kind switch
        {
            DeskThingKind.Drive => DeskThings.Drive(locale, thing, _host.Drives.Drives, _host.Drives.HasValue),
            DeskThingKind.Bluetooth => DeskThings.Bluetooth(locale, thing, _host.Bluetooth.Last),
            DeskThingKind.Battery => DeskThings.Battery(locale, thing, _host.DeviceBatteries.Last),
            DeskThingKind.Wifi => DeskThings.Wifi(locale, thing, _host.Networks.Last),
            DeskThingKind.Adapter => DeskThings.Adapter(locale, thing, _host.Networks.Last),
            _ => throw new InvalidOperationException($"no face for a desktop icon of a {thing.Kind}"),
        };
        face = DeskThings.Kept(face, _faceOf == (thing.Kind, thing.Id) ? _face : null);
        if (face.Shows is GraphTile graph && !_look.IsRow)
        {
            face = face with { Shows = graph with { Course = CourseNow() } };
        }

        return thing.Kind switch
        {
            DeskThingKind.Drive => DeskThings.Working(face, _disks.HasValue && _disks.Value.Activity?.Rates is { } rates ? DiskRules.RatesFor(thing.Id, rates) : null),
            DeskThingKind.Wifi or DeskThingKind.Adapter => DeskThings.Moving(locale, face, RateNow()),
            _ => face,
        };
    }

    /// <summary>The feed read again: the icon is drawn anew only where what it draws changed.</summary>
    private void OnThingChanged()
    {
        if (!_attached || _config.Thing is null || FaceNow() is not { } face)
        {
            return;
        }

        if (face.SameAs(_face))
        {
            return;
        }

        if (_face is null || face.Picture.Key != _face.Picture.Key)
        {
            Render();
            return;
        }

        // [S-24025] The same thing counting on: its words where they are others, its tile's figures where they stand, and nothing else.
        var (last, picture) = (_face, _face with { Shows = face.Shows });
        TakeFace(face);
        ShowTile();
        if (face.SameAs(picture))
        {
            return;
        }

        _name.Text = ShownName;
        LayFacts();
        if (face.State != last.State || face.Alarm != last.Alarm || face.Dim != last.Dim || face.LevelRole != last.LevelRole || _look.IsRow)
        {
            PaintHealth();
            Paint();
        }
        else if (_hovered)
        {
            PaintTip();
        }
    }

    /// <summary>[S-21762] The fact in its longest wording, for a screen reader; null for any other icon.</summary>
    internal string? Fact => _face?.Fact;

    /// <summary>[S-21761] Take the face to draw, and keep with the icon what the thing is called and is, for when it is away.</summary>
    private void TakeFace(DeskThingFace? face = null)
    {
        _face = face ?? FaceNow();
        _faceOf = _config.Thing is { } of ? (of.Kind, of.Id) : null;
        if (_face is { } now && _config.Thing is { } thing && DeskThings.Remember(thing, now, KindNow(thing)) && !_fixture.On && !_host.IsPreview)
        {
            _surface?.RequestSave();
        }

        var course = _course?.Id;
        WatchWork();
        if (_course?.Id != course)
        {
            // Another adapter's course, or the first.
            _face = FaceNow();
        }
    }

    /// <summary>What its list says the device is, as the list draws it; null for any other thing.</summary>
    private DeviceKind? KindNow(DeskThing thing) => thing.Kind switch
    {
        _ when !thing.IsDevice => null,
        _ when _heldFace is not null => thing.Device,
        DeskThingKind.Bluetooth => DeskThings.KindOf(thing, _host.Bluetooth.Last),
        _ => DeskThings.KindOf(thing, _host.DeviceBatteries.Last),
    };

    /// <summary>[S-21762] The tip of a thing: its name where the cell does not say it whole, then its facts, a line each; null when there is neither.</summary>
    private string? ThingTip(string name, bool cut)
    {
        IReadOnlyList<string> facts = _face?.Tip ?? [];

        // [S-20169] In a fence of icons alone the tip of one that is away is its word only.
        return cut && !DesktopCell.Silent(NamePlace, _config.HeldLook is not null) ? string.Join('\n', [name, .. facts]) : facts.Count > 0 ? string.Join('\n', facts) : null;
    }
}
