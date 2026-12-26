using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-24060] The live half of the thing a desktop icon stands for: its feed, watched while the icon is on a view that is shown, the face it
/// draws from the feed's last record, and what can be done with it. One for one icon and one thing; the icon's view owns it. Its other
/// half, which needs no feed, is <see cref="DeskThingRules"/>. It reads the host's own feeds, so many icons over one source cost one read.
/// </summary>
internal abstract class LiveThing(IWidgetHost host) : IDeskThingActs, IDisposable
{
    private readonly List<IDisposable> _watches = [];
    private Action? _changed;

    protected IWidgetHost Host { get; } = host;

    /// <summary>The thing as the icon's config has it now: its name and what was last known of it are the config's.</summary>
    public DeskThing Thing { get; private set; } = new();

    /// <summary>Whether its feed is watched now.</summary>
    public bool Watching { get; private set; }

    /// <summary>The config's thing, taken before every face: another object may stand for the same thing.</summary>
    public void Of(DeskThing thing) => Thing = thing;

    /// <summary>Watch its feed: <paramref name="changed"/> runs on the UI thread whenever its face may be another.</summary>
    public void Watch(Ticker ticker, Action changed)
    {
        // A feed that answers as it is asked for the first time is drawn by who watches it.
        Watching = true;
        Begin(ticker);
        _changed = changed;
    }

    /// <summary>Hold what it is read from (<see cref="Hold"/>), calling <see cref="Changed"/>.</summary>
    protected abstract void Begin(Ticker ticker);

    /// <summary>
    /// Hold only what the drawn face needs besides ([S-23771], [S-23772]): called after each face, inside the card's fault scope.
    /// <paramref name="face"/> null: the icon is not drawn from a feed now, so nothing more is held.
    /// </summary>
    /// <param name="row">The icon is a row, which has no tile.</param>
    public virtual void Follow(DeskThingFace? face, bool row)
    {
        // ignore: most things are told whole by their one feed
    }

    /// <summary>The face now, from the last record, its tile's course in it where it draws one.</summary>
    public abstract DeskThingFace Face(Locale locale);

    /// <summary>[S-24084] What the picture of a <see cref="PictureTile"/> is, once it is read; a new one is told as a change.</summary>
    public virtual ImageSource? Cover => null;

    /// <summary>What its list says the device is, as the list draws it; null for any other thing.</summary>
    public virtual DeviceKind? Listed => null;

    public virtual IReadOnlyList<FileCommand> Commands => [];

    public virtual void Run(FileCommand command) => throw new ArgumentOutOfRangeException(nameof(command), command, "the thing offers no such command");

    public virtual (string Glyph, string Text)? Act => null;

    public virtual bool OpensNothing => false;

    public virtual bool Open() => false;

    protected void Hold(IDisposable watch) => _watches.Add(watch);

    protected void Changed() => _changed?.Invoke();

    public virtual void Dispose()
    {
        _changed = null;
        Watching = false;
        foreach (var watch in _watches)
        {
            watch.Dispose();
        }

        _watches.Clear();
    }
}
