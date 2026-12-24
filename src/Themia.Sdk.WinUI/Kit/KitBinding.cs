using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-7061] The glue of a kit view: a source on one side, the list and its state panel on the
/// other. It reads the source on attach and whenever the source says it changed (never on a timer
/// of its own), decides the screen (<see cref="KitScreens.Decide"/>), plans the rows
/// (<see cref="KitPlanner.Plan"/>) and draws them; redraws on a language change and on its tick (the
/// ages); shows the sources' state over the content (<see cref="KitStatus"/>, [S-12481]); and carries out the actions the user picks: an open through the host's one launcher, a copy through
/// the host's clipboard, Refresh through the source, the rest through the view's handler.
/// Composition, not inheritance: the view owns one and forwards to it; Detach-safe twice.
/// </summary>
public sealed class KitBinding : IDisposable
{
    private const string Scope = "kit";

    private readonly IWidgetHost _host;
    private readonly Func<KitItem, IReadOnlyList<KitAction>> _actions;
    private readonly Action<KitItem, KitAction>? _handle;
    private KitSpec _spec;

    /// <summary>The spec the widget's own look was made for: a style's other spec takes that spec's look.</summary>
    private readonly KitSpec _first;

    private Ticker? _ticker;
    private IDisposable? _tick;
    private TimeSpan _tickInterval;
    private IKitSource? _source;
    private IKitConfig? _config;
    private WidgetArea _area;
    private bool _attached;

    /// <param name="glyph">The widget's glyph, over its state sentences.</param>
    /// <param name="actions">An item's actions, as the widget's spec gives them.</param>
    /// <param name="handle">Carries out the actions only the widget knows (a check, a rename, a delete), by <see cref="KitAction.Id"/>.</param>
    public KitBinding(IWidgetHost host, KitSpec spec, string glyph, Func<KitItem, IReadOnlyList<KitAction>> actions, Action<KitItem, KitAction>? handle = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(glyph);
        ArgumentNullException.ThrowIfNull(actions);

        _host = host;
        _spec = spec;
        _first = spec;
        _actions = actions;
        _handle = handle;
        Status = new KitStatus(host);
        State = new KitStatePanel(glyph, host) { Visibility = Visibility.Collapsed };

        // [S-18672] A load that failed with nothing held offers Retry: the user's Refresh.
        State.Retry = () => _source?.Show(refresh: true);
    }

    /// <summary>The list part: the view puts it in its slot (and the new one after <see cref="UseSpec"/>).</summary>
    public KitList List => _list ??= NewList(_spec);

    /// <summary>
    /// [S-16958] The items drawn on the item base in place of the kit's rows (the source, the screens, the state, the status and
    /// the actions stay the binding's); null: the kit's list.
    /// </summary>
    public ItemKit? Arranged { get; init; }

    /// <summary>[S-16958] What the view puts in its slot: the item base's list where it draws on it, else the kit's.</summary>
    public FrameworkElement Face => Arranged?.List ?? (FrameworkElement)List;

    /// <summary>[S-16958] Whether there is anything to walk: a click takes the keyboard then.</summary>
    public bool WantsKeys => Arranged?.List.WantsKeys ?? List.WantsKeys;

    private KitList? _list;

    /// <summary>
    /// [S-11942] What only the widget knows of a row the kit's list drew (its place on the view's links),
    /// and the moment before the rows are drawn again: handed to every list the binding makes.
    /// </summary>
    public Action<KitItem, FrameworkElement>? Decorate { get; init; }

    /// <inheritdoc cref="Decorate"/>
    public Action? Redrawing { get; init; }

    /// <summary>[S-7060] How the rows are drawn: the widget's own look (a part of its own on each row), or null for the spec's.</summary>
    public IKitLook? Look { get; init; }

    /// <summary>[S-12815] A line of the widget's own stands over the list: its rows start under it.</summary>
    public bool UnderLine { get; init; }

    /// <summary>[S-3307] The cursor moved onto an item (null: it let go).</summary>
    public Action<KitItem?>? CursorMoved { get; init; }

    /// <summary>[S-11930] What only the widget knows of a group's heading the list drew (its place on the view's links).</summary>
    public Action<KitGroup, FrameworkElement>? DecorateHeading { get; init; }

    private KitList NewList(KitSpec spec) => new(_host, spec, _actions, Run, Look is not null && ReferenceEquals(spec, _first) ? Look : null)
    {
        Clock = _clock,
        Decorate = Decorate,
        Redrawing = Redrawing,
        UnderLine = UnderLine,
        CursorMoved = CursorMoved,
        DecorateHeading = DecorateHeading,
    };

    /// <summary>[S-12481] [S-7064] The sources' state: the view lays it over its content (<see cref="KitStatus.Place"/>).</summary>
    public KitStatus Status { get; }

    /// <summary>The empty and problem state: the view puts it over the list.</summary>
    public KitStatePanel State { get; }

    /// <summary>[S-18805] What the head's search holds: the list shows the items it finds (empty: every item). Set, it draws again.</summary>
    public string Query
    {
        get => _query;
        set
        {
            if (!string.Equals(_query, value ?? string.Empty, StringComparison.Ordinal))
            {
                _query = value ?? string.Empty;
                Render();
            }
        }
    }

    private string _query = string.Empty;

    /// <summary>What the source held at the last draw.</summary>
    public KitRead Last { get; private set; } = new([], []);

    /// <summary>The screen of the last draw.</summary>
    public KitScreen Screen { get; private set; } = new(KitScreenKind.Loading, string.Empty, false, []);

    /// <summary>The area of the last draw.</summary>
    public WidgetArea Area => _area;

    /// <summary>
    /// [S-2050] The clock the rows' ages and times and the stale rule read: the real one, or a preview's
    /// sample moment, so a render draws the same ages at any hour.
    /// </summary>
    public Func<DateTimeOffset> Clock
    {
        get => _clock;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _clock = value;
            if (_list is not null)
            {
                _list.Clock = value;
            }
        }
    }

    private Func<DateTimeOffset> _clock = static () => DateTimeOffset.Now;

    /// <summary>
    /// [S-1303] [S-7042] The card menu's Refresh, while the widget has something to read, with the age
    /// of the oldest copy on screen ("Refresh · updated 4 min ago").
    /// </summary>
    public IReadOnlyList<WidgetAction> CardActions
        => _config is { Configured: true } && _source is not null
            ? [new WidgetAction(Glyphs.Refresh, KitFreshness.RefreshLabel(Strings.Current, Last.Outcomes, _clock()), () => _source?.Show(refresh: true))]
            : [];

    /// <summary>Start: listen to the source and the language, draw what it holds, and tell it the widget is on screen.</summary>
    /// <param name="tick">How often the list is redrawn for its ages.</param>
    public void Attach(Ticker ticker, IKitSource source, IKitConfig config, TimeSpan tick)
    {
        ArgumentNullException.ThrowIfNull(ticker);

        _ticker = ticker;
        _attached = true;
        if (Arranged is { } arranged)
        {
            arranged.Wire(_actions, Run, Decorate, Redrawing, CursorMoved);
        }
        else
        {
            List.Attach();
        }

        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        Apply(source, config, tick, show: true);
    }

    /// <summary>
    /// A changed config: the source it reads now, its fields and its tick. <paramref name="show"/> asks
    /// the source (a changed address, a new cap); a change of fields only redraws.
    /// </summary>
    public void Apply(IKitSource source, IKitConfig config, TimeSpan tick, bool show)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(config);

        if (!_attached)
        {
            return;
        }

        if (!ReferenceEquals(_source, source))
        {
            if (_source is not null)
            {
                _source.Changed -= OnChanged;
            }

            _source = source;
            _source.Changed += OnChanged;
        }

        _config = config;

        if (_tick is null || tick != _tickInterval)
        {
            _tick?.Dispose();
            _tickInterval = tick;

            // The ticker draws once as it subscribes.
            _tick = _ticker?.Subscribe(tick, Render);
        }

        if (show)
        {
            source.Show(refresh: false);
        }

        Render();
    }

    /// <summary>
    /// A widget whose style changes its look (Mail's table): the list is made again for the new spec
    /// and drawn; the view puts the returned list where the old one was. The status, the state panel,
    /// the source and the cursor's item stay.
    /// </summary>
    public KitList UseSpec(KitSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);

        if (ReferenceEquals(spec, _spec))
        {
            return List;
        }

        _spec = spec;
        List.Detach();
        _list = NewList(spec);

        if (_attached)
        {
            List.Attach();
            Render();
        }

        return List;
    }

    /// <summary>[S-660] The content area changed.</summary>
    public void Size(WidgetArea area)
    {
        _area = area;
        Render();
    }

    /// <summary>Drop the keyboard cursor (the widget now reads something else).</summary>
    public void ReleaseCursor()
    {
        if (Arranged is { } arranged)
        {
            arranged.List.Release();
        }
        else
        {
            List.Release();
        }
    }

    /// <summary>[S-7020] A key from the lease.</summary>
    public bool HandleKey(WidgetKey key) => Arranged?.List.HandleKey(key) ?? List.HandleKey(key);

    private void OnLanguage(Locale locale) => Render();

    private void OnChanged() => Render();

    /// <summary>[S-20165] The source was read and drawn: what a view shows of the whole beside its rows (a head's overview) follows <see cref="Last"/>.</summary>
    public event Action? Drawn;

    /// <summary>Read the source and draw it.</summary>
    public void Render()
    {
        if (_attached && _source is not null && _config is not null)
        {
            Draw(_source, _config);
            Drawn?.Invoke();
        }
    }

    private void Draw(IKitSource source, IKitConfig config)
    {
        var read = source.Read();
        Last = read;

        if (read.Stated is null && !config.Configured)
        {
            // [S-12835] Not set up: the card's compact Set up line says so over the face, the list's rows empty under it.
            Screen = new KitScreen(KitScreenKind.NoAccounts, string.Empty, false, []);
            ShowFace(read);
            return;
        }

        if (read.Stated is { } stated)
        {
            Screen = KitScreen.Of(stated);
        }
        else
        {
            // [S-18805] A search from the head keeps the items it finds; one that hides them all says nothing matches.
            var all = KitItems.Clean(read.Items, read.WebHosts);
            var items = KitSearch.Found(all, Query);
            var hidden = KitSearch.HidesAll(all.Count, items.Count, Query);
            var empty = hidden ? Str.Kit_HeadNoMatch.Text()
                : read.EmptySentence is { } own ? own.Text() : _spec.Empty();
            Screen = KitScreens.Decide(Strings.Current, read.Accounts, read.Chosen ?? [], read.Outcomes, items.Count, empty, grantPage: read.GrantPage, now: _clock(), switchedOff: read.SwitchedOff, emptyShorter: hidden ? null : [.. read.EmptyShorter.Select(w => w.Text())]);

            if (Screen.Kind == KitScreenKind.NoAccounts)
            {
                // [S-12835] No account: the card's compact Set up line says so over the face.
                ShowFace(read);
                return;
            }

            if (Screen.Kind == KitScreenKind.Items)
            {
                State.Hide();
                Face.Visibility = Visibility.Visible;
                var now = _clock();
                if (Arranged is { } arranged)
                {
                    arranged.List.Size(_area);
                    arranged.Show(items, now);
                }
                else
                {
                    List.Show(items, KitPlanner.Plan(_area, _spec, config.Choices), _area, now);
                }

                // [S-7042] The one stale rule: a copy on screen the last attempt of some source could
                // not improve on is the status's problem glyph, one line per source and problem, after
                // the widget's own notes (a change waiting or refused).
                Status.Show([.. read.Notes, .. KitFreshness.Lines(Strings.Current, read.Outcomes, now)], source.Busy, Screen.OffersAccounts);
                return;
            }
        }

        // WR-44, WR-46: the message base in place of the list, on the item base and the kit's list alike: no item drawn.
        ClearFace();
        State.Show(Screen);
        Status.Show(read.Notes, source.Busy);
    }

    /// <summary>[S-1862] Not set up: nothing drawn (the card's Set up message stands in place of the face).</summary>
    private void ShowFace(KitRead read)
    {
        ClearFace();
        State.ShowFace();
        Status.Show(read.Notes, _source?.Busy ?? false);
    }

    /// <summary>The face with nothing in it, taken down under the message.</summary>
    private void ClearFace()
    {
        if (Arranged is { } arranged)
        {
            arranged.Clear();
        }
        else
        {
            List.Clear();
        }

        Face.Visibility = Visibility.Collapsed;
    }

    /// <summary>Carry out an action the user picked (a menu line, a double-click, a key).</summary>
    private void Run(KitItem item, KitAction action)
    {
        switch (action.Kind)
        {
            case KitActionKind.Open or KitActionKind.OpenTo when action.Target is { } target:
                // [S-7062] Through the host's one launcher, which classifies the address again on the
                // literal string it hands the shell; a preview opens nothing.
                if (!_host.IsPreview)
                {
                    _host.Launcher.Open(target.OriginalString);
                }

                break;

            case KitActionKind.CopyLink or KitActionKind.CopyText when action.Text is { Length: > 0 } text:
                // A preview's sample is never put on the user's clipboard.
                if (!_host.IsPreview && !_host.CopyText(text))
                {
                    Log.Warn(Scope, "could not copy to the clipboard");
                }

                break;

            case KitActionKind.Refresh:
                _source?.Show(refresh: true);
                break;

            default:
                if (_handle is null)
                {
                    Log.Warn(Scope, $"no handler for a {action.Kind} action");
                    return;
                }

                _handle(item, action);
                break;
        }
    }

    public void Dispose()
    {
        if (!_attached)
        {
            return;
        }

        _attached = false;
        Strings.Changed -= OnLanguage;

        if (_source is not null)
        {
            _source.Changed -= OnChanged;
            _source = null;
        }

        _tick?.Dispose();
        _tick = null;
        _ticker = null;
        if (Arranged is { } arranged)
        {
            arranged.Detach();
        }
        else
        {
            List.Detach();
        }

        State.Detach();
        Status.Detach();
    }
}
