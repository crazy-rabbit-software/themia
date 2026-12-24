using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Timers;
using Themia.Sdk.Bases;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Timers;
using Themia.Widget.Stopwatch;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21555] The stopwatch on the timers' one frame: <see cref="StopwatchCard"/> says what it reads, <see cref="TimeFrameView"/> where it
/// stands, and its laps' table is drawn here (<see cref="CardTableView"/>). Every control is on the card's menu too.
/// </summary>
internal sealed partial class StopwatchView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetSizeAware, IWidgetContextActions, IWidgetInset, IWidgetGroundAware
{
    /// <summary>The frame keeps the insets itself: its title bar reaches the card's edges.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    private static event Action<StopwatchConfig>? Acted;

    private readonly TimeFrameView _frame;

    /// <summary>Bare: the frame's box for it already stands on the inset.</summary>
    private readonly CardTableView _laps = new() { Scrolls = true, Bare = true };

    private Ticker? _ticker;
    private StopwatchConfig _config = new();
    private StopwatchState _state = StopwatchState.None;
    private IDisposable? _subscription;
    private IWidgetSurface? _surface;

    public StopwatchView(IWidgetHost host)
    {
        _frame = new TimeFrameView(host) { Table = _laps, TableLaid = List };
        _frame.Head.Titled(() => StopwatchStr.Stopwatch_Label.Text());
        Children.Add(_frame);
    }

    /// <summary>What the card shows the time at; a sample's stands still at the moment it was made.</summary>
    private Func<TimeSpan> _clock = Now;

    private static TimeSpan Now() => System.Diagnostics.Stopwatch.GetElapsedTime(0);

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _frame.Attach(_surface);
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        Acted -= OnActed;
        Acted += OnActed;
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        var next = config as StopwatchConfig ?? new StopwatchConfig();

        // Only another config is read again: the one held is this view's own writing.
        if (!ReferenceEquals(next, _config))
        {
            _config = next;
            _state = _config.Record.ToState(DateTimeOffset.UtcNow, Now());
        }

        _frame.Use(_config.Head);
        Run();
        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _frame.Size(area);
        if (_ticker is not null)
        {
            Render();
        }
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Head.Relabel();
        Render();
    }

    private void OnActed(StopwatchConfig config)
    {
        if (!ReferenceEquals(config, _config) || _ticker is null)
        {
            return;
        }

        _state = _config.Record.ToState(DateTimeOffset.UtcNow, Now());
        Run();
        Render();
    }

    private void Act(Func<StopwatchState, StopwatchState> change)
    {
        if (_ticker is null)
        {
            return;
        }

        var next = change(_state);
        if (next == _state)
        {
            return;
        }

        _state = next;
        _config.Store(StopwatchRecord.Of(_state, DateTimeOffset.UtcNow, Now()));
        _surface?.RequestSave();
        Run();
        Render();
        Acted?.Invoke(_config);
    }

    private void Toggle() => Act(state => state.Act(Now()));

    private void Lap() => Act(state => state.Lap(Now()));

    private void Reset() => Act(_ => StopwatchState.None);

    private void Run()
    {
        var wanted = _state.Running && _ticker is not null;

        if (wanted == (_subscription is not null))
        {
            return;
        }

        if (wanted)
        {
            _subscription = _ticker!.Subscribe(TimeSpan.FromSeconds(1), Render);
        }
        else
        {
            _subscription?.Dispose();
            _subscription = null;
        }
    }

    public bool HandleKey(WidgetKey key) => Do(StopwatchKeys.Of(key));

    public bool HandleText(char character) => Do(StopwatchKeys.Letter(character));

    private bool Do(ControlKey command)
    {
        if (_ticker is null)
        {
            return false;
        }

        switch (command)
        {
            case ControlKey.Toggle:
                Toggle();
                return true;
            case ControlKey.Lap:
                Lap();
                return true;
            case ControlKey.Reset:
                Reset();
                return true;
            default:
                return false;
        }
    }

    /// <summary>[S-18690] Every control that does something now is a line of the card's menu, the title bar's own lines after them.</summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
    [
        .. StopwatchCard.Actions(Strings.Current, _state, Toggle, Lap, Reset).Where(a => a.Enabled).Select(a => new WidgetAction(a.Glyph, a.Name, a.Run)),
        .. _frame.Head.Actions,
    ];

    // ---- drawing ----------------------------------------------------------------------------

    private void Render()
    {
        var locale = Strings.Current;
        _now = _clock();
        var aside = StopwatchCard.Aside(locale, _state);
        var titled = Titled;
        Show(titled);

        // Whether the title bar has room for "paused" is known once it was told: the lap's line says it where it has none.
        if (aside.Length > 0 && titled != Titled)
        {
            Show(!titled);
        }

        void Show(bool said) => _frame.Show(StopwatchCard.Shown(locale, _config, _state, _now, Toggle, Lap, Reset, said), aside);
    }

    /// <summary>[S-21555] The title bar stands and says the aside.</summary>
    private bool Titled => _config.Head.Place != HeadPlace.Hidden && _frame.Head.Head.Aside.Length > 0;

    /// <summary>The moment the card shows: the table is laid out later in the pass, and reads the same one.</summary>
    private TimeSpan _now;

    private void List(TimeRowsPlan? plan)
    {
        if (plan is { } room)
        {
            var locale = Strings.Current;
            _laps.Show(StopwatchCard.Columns(locale, room.Box.Width), StopwatchCard.Rows(locale, _state, _now, room.Box.Width));
        }
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        Acted -= OnActed;
        _frame.Detach();
        _subscription?.Dispose();
        _subscription = null;

        // A key the lease delivers after the card left ([S-802]) must not press a detached stopwatch.
        _ticker = null;
    }
}
