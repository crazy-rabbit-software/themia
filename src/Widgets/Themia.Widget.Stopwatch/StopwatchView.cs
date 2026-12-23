using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Stopwatch;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// [S-18701] The stopwatch: its one item on the base its Style picks (<see cref="StopwatchFace"/>), its controls on the item
/// and every one of them on the card's menu. [S-18702] In the Row style its laps stand under the item as thin rows, as many
/// as the card's height holds.
/// </summary>
internal sealed partial class StopwatchView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetSizeAware, IWidgetContextActions, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20055] The item keeps its base's inset; [S-20720] the gauge its form's, in the card's whole box.</summary>
    public ContentInset Inset => _config.OnBase is null ? ContentInset.None : ContentInset.Of(_config);

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _face.ApplyGround(ground);

    private static event Action<StopwatchConfig>? Acted;

    private readonly ItemFace _face;
    private readonly ItemList _laps;

    private Ticker? _ticker;
    private StopwatchConfig _config = new();
    private StopwatchState _state = StopwatchState.None;
    private IDisposable? _subscription;
    private IWidgetSurface? _surface;
    private WidgetArea _area;

    public StopwatchView(IWidgetHost host)
    {
        _face = new ItemFace(host);
        _laps = new ItemList(host) { LightsItems = false, Arrangement = ItemStyle.ColumnList };
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        SetRow(_laps, 1);
        Children.Add(_face);
        Children.Add(_laps);
    }

    private static TimeSpan Now() => System.Diagnostics.Stopwatch.GetElapsedTime(0);

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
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

        Run();
        Lay();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
    }

    private void OnLanguage(Locale locale) => Render();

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

    /// <summary>[S-18690] Every control is a line of the card's menu.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => ItemControlsPanel.Actions(Controls());

    private IReadOnlyList<Themia.Sdk.Bases.ItemControl> Controls() => StopwatchFace.ControlsOf(Strings.Current, _state, Toggle, Lap, Reset);

    // ---- drawing ----------------------------------------------------------------------------

    private void Lay()
    {
        if (_config.OnBase is null)
        {
            _face.InGauge(StopwatchFace.Gauge);
        }
        else
        {
            _face.In(_config);
        }

        // [S-18702] The laps under the Row's item, in the room the card leaves under it.
        var row = _config.Style == StopwatchStyle.Row;
        var item = Themia.Sdk.Bases.ItemBases.Size(Themia.Sdk.Bases.ItemBase.Row, StopwatchFace.Shape, ItemGrids.Of(this)).Height;
        _face.Height = row ? item : double.NaN;
        RowDefinitions[0].Height = row ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        RowDefinitions[1].Height = row ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        _laps.Visibility = row ? Visibility.Visible : Visibility.Collapsed;
        if (_area.Width > 0)
        {
            _face.Size(row ? _area with { Height = item } : _area);
            _laps.Size(_area with { Height = Math.Max(0, _area.Height - item) });
        }

        Render();
    }

    private void Render()
    {
        var locale = Strings.Current;
        var now = Now();
        var controls = Controls();
        if (_config.OnBase is null)
        {
            _face.ShowGauge(StopwatchFace.Fill(locale, _state, now), controls);
        }
        else
        {
            _face.Show(StopwatchFace.Item(locale, _state, now, controls), new ItemDraw([], StopwatchFace.Shape));
        }

        if (_config.Style == StopwatchStyle.Row)
        {
            _laps.Show(StopwatchFace.Laps(locale, _state), new ItemDraw([], StopwatchFace.LapShape));
        }
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        Acted -= OnActed;
        _subscription?.Dispose();
        _subscription = null;

        // A key the lease delivers after the card left ([S-802]) must not press a detached stopwatch.
        _ticker = null;
    }
}
