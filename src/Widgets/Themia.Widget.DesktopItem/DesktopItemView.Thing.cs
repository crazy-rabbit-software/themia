using Microsoft.UI.Xaml.Media;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-21760]..[S-21763] An own icon that stands for a live thing (a drive, a device): the feed of its kind, watched while the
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
        (DeskThingKind Kind, bool Chosen)? wanted = _attached && Own && !_fixture.On && !_host.IsPreview && _config.Thing is { } thing ? (thing.Kind, thing.Chosen) : null;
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
        if (wanted is not { } of || _ticker is not { } ticker)
        {
            return;
        }

        if (of.Kind == DeskThingKind.Drive)
        {
            _thingWatches.Add(_host.Drives.Watch(ticker, OnThingChanged));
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

    /// <summary>The face now, from the feed's last record.</summary>
    private DeskThingFace? FaceNow()
    {
        if (!Own || _config.Thing is not { } thing)
        {
            return null;
        }

        var locale = Strings.Current;
        return _heldFace ?? thing.Kind switch
        {
            DeskThingKind.Drive => DeskThings.Drive(locale, thing, _host.Drives.Drives, _host.Drives.HasValue),
            DeskThingKind.Bluetooth => DeskThings.Bluetooth(locale, thing, _host.Bluetooth.Last),
            DeskThingKind.Battery => DeskThings.Battery(locale, thing, _host.DeviceBatteries.Last),
            _ => throw new InvalidOperationException($"no face for a desktop icon of a {thing.Kind}"),
        };
    }

    /// <summary>The feed read again: the icon is drawn anew only where what it draws changed.</summary>
    private void OnThingChanged()
    {
        if (!_attached || _config.Thing is null || FaceNow() is not { } face || face.SameAs(_face))
        {
            return;
        }

        if (_face is null || face.Picture.Key != _face.Picture.Key)
        {
            Render();
            return;
        }

        // The same picture: its words and its level alone, so a walk that only counted bytes never blinks the icon.
        TakeFace();
        _name.Text = ShownName;
        LayFacts();
        PaintHealth();
        Paint();
    }

    /// <summary>[S-21762] The fact in its longest wording, for a screen reader; null for any other icon.</summary>
    internal string? Fact => _face?.Fact;

    /// <summary>[S-21761] Take the face to draw, and keep with the icon what the thing is called and is, for when it is away.</summary>
    private void TakeFace()
    {
        _face = FaceNow();
        if (_face is { } face && _config.Thing is { } thing && DeskThings.Remember(thing, face, KindNow(thing)) && !_fixture.On && !_host.IsPreview)
        {
            _surface?.RequestSave();
        }
    }

    /// <summary>What its list says the device is, as the list draws it; null for a drive.</summary>
    private DeviceKind? KindNow(DeskThing thing) => thing.Kind switch
    {
        DeskThingKind.Drive => null,
        _ when _heldFace is not null => thing.Device,
        DeskThingKind.Bluetooth => DeskThings.KindOf(thing, _host.Bluetooth.Last),
        _ => DeskThings.KindOf(thing, _host.DeviceBatteries.Last),
    };

    /// <summary>
    /// [S-21762] A drive's picture: the shell's own icon of a local drive that is there, as every drive list draws it, else its
    /// kind's stock icon (a share is never asked for one). [S-21775] A device's is drawn for its kind.
    /// </summary>
    private async Task<ImageSource?> ThingPictureAsync(DeskThingFace face, int pixels)
    {
        if (face.Picture.Device is { } device)
        {
            return await DevicePictures.GetAsync(device, pixels, PictureAsync).ConfigureAwait(true);
        }

        if (face.Picture.Drive is not { } drive)
        {
            return null;
        }

        if (drive is { State: DriveState.Ready, Kind: not VolumeKind.Network } && !_host.IsPreview && !_fixture.On)
        {
            return await AppIconSource.GetAsync(drive.Root, pixels, AppIconSource.ThemeOf(this), $"{drive.Label}|{drive.Total}").ConfigureAwait(true);
        }

        return DriveRules.StockIcon(drive) is { } stock ? await _host.FileIcons.DriveIconAsync(stock, pixels).ConfigureAwait(true) : null;
    }

    /// <summary>[S-21762] The tip of a thing: its name where the cell does not say it whole, then its facts, a line each; null when there is neither.</summary>
    private string? ThingTip(string name, bool cut)
    {
        IReadOnlyList<string> facts = _face?.Tip ?? [];

        // [S-20169] In a fence of icons alone the tip of one that is away is its word only.
        return cut && !DesktopCell.Silent(NamePlace, _config.HeldLook is not null) ? string.Join('\n', [name, .. facts]) : facts.Count > 0 ? string.Join('\n', facts) : null;
    }
}
