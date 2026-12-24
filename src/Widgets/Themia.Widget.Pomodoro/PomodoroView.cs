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
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21566] The Pomodoro on the timers' one frame: <see cref="PomodoroCard"/> says what it reads, <see cref="TimeFrameView"/> where it stands,
/// and the phases to come are drawn here (<see cref="CardTableView"/>). Every control is on the card's menu, the two nudges there alone.
/// </summary>
internal sealed partial class PomodoroView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetSizeAware, IWidgetContextActions, IWidgetInset, IWidgetGroundAware
{
    /// <summary>The frame keeps the insets itself: its title bar reaches the card's edges.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    private readonly TimeFrameView _frame;

    /// <summary>Bare: the frame's box for it already stands on the inset.</summary>
    private readonly CardTableView _list = new() { Scrolls = true, Bare = true };

    private readonly PomodoroActs _acts;

    private IWidgetSurface? _surface;
    private Ticker? _ticker;
    private PomodoroConfig _config = new();
    private IReadOnlyList<PomodoroPhaseSpec> _phases = PomodoroConfig.Classic();
    private int[] _lengths = [];
    private PomodoroState _state;

    private int _length;
    private IDisposable? _subscription;
    private bool _preview;

    private bool _skipFirstTick;

    private bool _running;

    public PomodoroView(IWidgetHost host)
    {
        _acts = new PomodoroActs(() => SetRunning(!_running), () => Nudge(-1), () => Nudge(+1), Reset, Skip);
        _frame = new TimeFrameView(host) { Table = _list, TableLaid = List };
        Children.Add(_frame);

        ApplyPhases();
        Load(PomodoroCycle.Fresh(_config));
    }

    public void Bind(IWidgetSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        _surface = surface;
        _preview = surface.IsPreview;
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _frame.Attach(_surface);
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Head.Relabel();
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as PomodoroConfig ?? new PomodoroConfig();
        ApplyPhases();

        // [S-8112] While the timer is stopped the clock follows the phase's configured length, so changing it
        // moves the digits and the sections together. While it runs the countdown owns the seconds left and
        // loads the next phase itself at the flip; a phase that is gone (fewer phases now) starts the cycle again.
        var index = PomodoroCycle.Normalise(_state.Index, _lengths.Length);
        if (!_running || index != _state.Index)
        {
            Load(new PomodoroState(index, _lengths[index]));
        }

        _frame.Use(_config.Head);
        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        var titled = Titled;
        _area = area;
        _frame.Size(area);
        if (_ticker is not null && titled != Titled)
        {
            Render();
        }
    }

    private WidgetArea _area;

    /// <summary>[S-21569] The card has its title bar, or is too small for one; one not measured yet counts as such.
    /// The area begins one inset under the card's top edge, which the frame's negative margin takes back: the card is that much taller.</summary>
    private bool Titled => PomodoroCard.Titled(_config.Head.Place != HeadPlace.Hidden, _area.Width, _area.Height - _frame.Head.Margin.Top);

    private void ApplyPhases()
    {
        _phases = PomodoroCycle.Phases(_config);
        _lengths = PomodoroCycle.Lengths(_config);
    }

    private void SetRunning(bool running)
    {
        if (_running == running)
        {
            return;
        }

        _running = running;

        if (running)
        {
            _skipFirstTick = true;
            _subscription = _ticker?.Subscribe(TimeSpan.FromSeconds(1), Tick);
        }
        else
        {
            _subscription?.Dispose();
            _subscription = null;
        }

        Render();
    }

    public bool HandleKey(WidgetKey key)
    {
        if (_ticker is null)
        {
            return false;
        }

        var nudge = PomodoroKeys.Nudge(key);
        if (nudge != 0)
        {
            Nudge(nudge);
            return true;
        }

        switch (PomodoroKeys.Of(key))
        {
            case ControlKey.Toggle:
                SetRunning(!_running);
                return true;

            case ControlKey.Next:
                Skip();
                return true;

            case ControlKey.Reset:
                Reset();
                return true;

            default:
                return false;
        }
    }

    private void Reset()
    {
        SetRunning(false);
        Load(PomodoroCycle.Fresh(_config));
        Render();
    }

    private void Skip()
    {
        var tick = PomodoroCycle.Skip(_state, _lengths, _config.Repeat);
        Load(new PomodoroState(tick.Index, tick.RemainingSeconds));
        if (tick.Stopped)
        {
            SetRunning(false);
        }

        Render();
    }

    private void Load(PomodoroState state)
    {
        var index = PomodoroCycle.Normalise(state.Index, _lengths.Length);
        _state = state with { Index = index };
        _length = _lengths.Length > 0 ? _lengths[index] : state.RemainingSeconds;
    }

    private void Nudge(int direction)
    {
        if (PomodoroNudge.Apply(_state, _length, direction) is { } nudged)
        {
            _state = nudged.State;
            _length = nudged.LengthSeconds;
            Render();
        }
    }

    private void Tick()
    {
        if (_skipFirstTick)
        {
            _skipFirstTick = false;
            return;
        }

        if (!_running)
        {
            return;
        }

        var tick = PomodoroCycle.Advance(_state, _lengths, _config.Repeat);
        if (tick.Flipped)
        {
            Load(new PomodoroState(tick.Index, tick.RemainingSeconds));
        }
        else
        {
            _state = new PomodoroState(tick.Index, tick.RemainingSeconds);
        }

        // [S-152] The flip is the only thing that sounds, and it announces the phase being ENTERED.
        // Never from a preview card: it makes no sound ([S-1251]).
        if (tick.Flipped && !_preview && _phases.Count > 0)
        {
            SoundCue.Play(PomodoroSounds.Wave(_config.Sound, PomodoroCycle.Entering(_phases[_state.Index].Kind), _config.EffectiveVolume));
        }

        // [S-8114] The end of a cycle that does not repeat: the first phase is loaded, the timer stops.
        if (tick.Stopped)
        {
            SetRunning(false);
        }

        Render();
    }

    /// <summary>[S-18690] Every control that does something now is a line of the card's menu, the title bar's own lines after them.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
    {
        get
        {
            var (locale, plan) = (Strings.Current, Plan());
            var face = PomodoroCard.Actions(locale, plan, _acts).Select(a => a.Action).ToList();
            return
            [
                .. face.Take(1).Concat(PomodoroCard.Nudges(locale, plan, _acts)).Concat(face.Skip(1)).Where(a => a.Enabled).Select(a => new WidgetAction(a.Glyph, a.Name, a.Run)),
                .. _frame.Head.Actions,
            ];
        }
    }

    // ---- drawing ----------------------------------------------------------------------------

    /// <summary>[S-21561] When the phase ends, held while the ticks fall a little early or late; null while it stands.</summary>
    private DateTimeOffset? _ends;

    /// <summary>What the clock says; a sample's is the sample day's.</summary>
    private Func<DateTimeOffset> _clock = static () => DateTimeOffset.Now;

    private PomodoroPlan Plan() => PomodoroPlan.Of(_config, _state, _length, _ends);

    private void Render()
    {
        if (_lengths.Length == 0)
        {
            return;
        }

        _ends = _running ? PomodoroPlan.End(_ends, _clock(), _state.RemainingSeconds) : null;
        var (locale, plan) = (Strings.Current, Plan());

        // The title is the phase, not a name of the widget: nobody renames it.
        _frame.Head.Head.Title = PomodoroWords.Name(locale, plan);
        _frame.Show(PomodoroCard.Shown(locale, plan, TimeZoneInfo.Local, _acts, Titled), PomodoroWords.Round(locale, plan));
    }

    private void List(TimeRowsPlan? room)
    {
        if (room is { } given)
        {
            var (shape, rows) = PomodoroCard.List(Strings.Current, Plan(), TimeZoneInfo.Local, given);
            _list.Show(shape, rows);
        }
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        _subscription?.Dispose();
        _subscription = null;
        _running = false;

        // A key the lease delivers after the card left ([S-802]) must not start a detached timer.
        _ticker = null;
    }
}
