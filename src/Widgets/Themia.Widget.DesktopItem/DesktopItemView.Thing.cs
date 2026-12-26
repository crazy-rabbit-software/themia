using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-21760]..[S-21763] An own icon that stands for a live thing (a drive, a device, a network): the feed of its kind, watched while the
/// icon is on a view that is shown and at the cadence of the same thing's card, and the face it draws from that feed's last
/// record (<see cref="DeskThings"/>). Everything else about it is an own icon's.
/// </summary>
internal sealed partial class DesktopItemView
{
    /// <summary>[S-24060] The live half of the thing the icon stands for; null for any other icon.</summary>
    private LiveThing? _live;

    /// <summary>[S-24062] The card's fault scope, for the feeds that know no card; made anew as the card starts the view and hands it a config.</summary>
    private Ticker.Guard? _guard;

    /// <inheritdoc />
    public IDeskThingActs? Thing => _live;

    /// <summary>What the icon draws of its thing; null for any other icon.</summary>
    private DeskThingFace? _face;

    /// <summary>Which thing <see cref="_face"/> is of: another's is never kept for this one.</summary>
    private DeskThing? _faceOf;

    /// <summary>A preview's face in place of the feed's: a render never shows this PC's drives and devices.</summary>
    private DeskThingFace? _heldFace;

    /// <summary>[S-21762] Whether the thing is away: the icon says why.</summary>
    private bool Away => _face?.State == DeskThingState.Away;

    /// <summary>
    /// [S-21763] Hold the thing's feed while the icon stands for one that is shown, and let go of it otherwise; another thing is another live
    /// half. A picture of an icon (Add icon's page) reads the feeds' last records and watches none.
    /// </summary>
    private void WatchThing()
    {
        var thing = Own && !_fixture.On ? _config.Thing : null;
        if (thing is null || _live is null || !_attached || !DeskThings.Same(_live.Thing, thing))
        {
            _live?.Dispose();
            _live = thing is null ? null : ThingKind.Of(thing.Kind).Live(_host);
        }

        if (_live is not { } live || thing is null)
        {
            return;
        }

        live.Of(thing);
        if (_attached && !live.Watching && _host.ShowsThisPc && _ticker is { } ticker)
        {
            using var scope = _guard?.Enter();
            live.Watch(ticker, () => _guard?.Run(OnThingChanged));
        }
    }

    /// <summary>The face now, from the feed's last record; a preview's own in its place.</summary>
    private DeskThingFace? FaceNow()
    {
        if (!Own || _config.Thing is not { } thing)
        {
            return null;
        }

        if (_heldFace is { } held)
        {
            return held;
        }

        // The page may have chosen another before the config is told of as changed: only its own thing's face is drawn.
        if (_live is null || !DeskThings.Same(_live.Thing, thing))
        {
            WatchThing();
        }

        return _live is { } live ? DeskThings.Kept(live.Face(Strings.Current), _faceOf is { } of && DeskThings.Same(of, thing) ? _face : null) : null;
    }

    /// <summary>The feed read again: the icon is drawn anew only where what it draws changed.</summary>
    private void OnThingChanged()
    {
        if (!_attached || FaceNow() is not { } face)
        {
            return;
        }

        if (face.SameAs(_face))
        {
            if (!ReferenceEquals(Cover, _coverDrawn))
            {
                ShowTile();
            }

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
        _faceOf = _config.Thing?.Clone();
        if (_face is { } now && _config.Thing is { } thing && DeskThings.Remember(thing, now, !thing.IsDevice ? null : _heldFace is not null ? thing.Device : _live?.Listed) && !_fixture.On && !_host.IsPreview)
        {
            _surface?.RequestSave();
        }

        if (_live is { Watching: true } live)
        {
            using var scope = _guard?.Enter();
            live.Follow(_face, _look.IsRow);
        }
    }

    /// <summary>[S-21762] The tip of a thing: its name where the cell does not say it whole, then its facts, a line each; null when there is neither.</summary>
    private string? ThingTip(string name, bool cut)
    {
        IReadOnlyList<string> facts = _face?.Tip ?? [];

        // [S-20169] In a fence of icons alone the tip of one that is away is its word only.
        return cut && !DesktopCell.Silent(NamePlace, _config.HeldLook is not null) ? string.Join('\n', [name, .. facts]) : facts.Count > 0 ? string.Join('\n', facts) : null;
    }
}
