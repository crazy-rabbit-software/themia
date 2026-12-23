using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Pomodoro;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// [S-18704] The Pomodoro: its one item on the base its Style picks (<see cref="PomodoroFace"/>), its controls on the item and
/// every one of them on the card's menu. The cycle (its phases, the flip and its sound, a nudge, Skip, Reset) is as before.
/// </summary>
internal sealed partial class PomodoroView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetSizeAware, IWidgetContextActions, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20055] The item keeps its base's inset; [S-20720] the gauge its form's, in the card's whole box.</summary>
    public ContentInset Inset => _config.OnBase is null ? ContentInset.None : ContentInset.Of(_config);

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _face.ApplyGround(ground);

    private readonly ItemFace _face;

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
        _face = new ItemFace(host);
        Children.Add(_face);

        ApplyPhases();
        Load(PomodoroCycle.Fresh(_config));
    }

    public void Bind(IWidgetSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        _preview = surface.IsPreview;
        Render();
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    private void OnLanguage(Locale locale) => Lay();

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

        Lay();
    }

    public void ApplySize(WidgetArea area) => _face.Size(area);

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

    /// <summary>[S-18690] Every control is a line of the card's menu.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => ItemControlsPanel.Actions(Controls());

    private IReadOnlyList<ItemControl> Controls() => PomodoroFace.ControlsOf(
        Strings.Current, _running, PomodoroNudge.Can(_state, _length, -1), PomodoroNudge.Can(_state, _length, +1),
        () => SetRunning(!_running), () => Nudge(-1), () => Nudge(+1), Reset, Skip);

    private void Lay()
    {
        if (_config.OnBase is null)
        {
            _face.InGauge(PomodoroFace.Gauge(_config));
        }
        else
        {
            _face.In(_config);
        }

        Render();
    }

    private void Render()
    {
        if (_lengths.Length == 0)
        {
            return;
        }

        var locale = Strings.Current;
        if (_config.OnBase is null)
        {
            _face.ShowGauge(PomodoroFace.Fill(locale, _config, _state.Index, _state.RemainingSeconds, _length), Controls());
        }
        else
        {
            _face.Show(PomodoroFace.Item(locale, _config, _state.Index, _state.RemainingSeconds, _length, Controls()), new ItemDraw([], PomodoroFace.Shape));
        }

        AutomationProperties.SetName(this, PomodoroCycle.Caption(locale, _phases, _state.Index));
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _subscription?.Dispose();
        _subscription = null;
        _running = false;

        // A key the lease delivers after the card left ([S-802]) must not start a detached timer.
        _ticker = null;
    }
}
