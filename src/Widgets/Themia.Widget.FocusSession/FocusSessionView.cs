using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.FocusSession;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4420] A focus session, as Windows' Focus: a length, Start, the time left counting down, End. While
/// it runs it holds Windows' do not disturb ([S-4423]); a Windows focus session started elsewhere shows
/// as such ([S-4424]). The session is the app's one (<see cref="IWidgetHost.Focus"/>): every focus
/// widget shows it. [S-18706] Its one item on the base its Style picks, or the gauge; its control Start or End session.
/// The second tick runs only while a session does ([S-4422]).
/// </summary>
internal sealed partial class FocusSessionView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetSizeAware, IWidgetContextActions, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20055] The item keeps its base's inset; [S-20720] the gauge its form's, in the card's whole box.</summary>
    public ContentInset Inset => _config.OnBase is null ? ContentInset.None : ContentInset.Of(_config);

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _face.ApplyGround(ground);

    private readonly ItemFace _face;

    private FocusSessionConfig _config = new();
    private readonly IWidgetHost _host;
    private IWidgetSurface? _surface;
    private IDisposable? _lease;
    private Ticker? _ticker;
    private IDisposable? _seconds;
    private FocusSnapshot _preview = new(FocusSessionState.Idle, ToggleReading.Pending, false, false);
    private bool _ticking;
    private bool _detached = true;

    public FocusSessionView(IWidgetHost host)
    {
        _host = host;
        _face = new ItemFace(host);
        Children.Add(_face);
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        _ticker = ticker;
        if (_surface is not { IsPreview: true })
        {
            _lease = _host.Focus.Acquire(OnChanged);
        }

        PointerEntered += OnPointerEntered;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as FocusSessionConfig ?? new FocusSessionConfig();
        Lay();
    }

    public void ApplySize(WidgetArea area) => _face.Size(area);

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        PointerEntered -= OnPointerEntered;
        Strings.Changed -= OnLanguage;
        _seconds?.Dispose();
        _seconds = null;
        _ticking = false;
        _lease?.Dispose();
        _lease = null;
        _ticker = null;
    }

    private FocusSnapshot Snapshot => _lease is null ? _preview : _host.Focus.Snapshot;

    /// <summary>[S-18690] Its one control is a line of the card's menu too.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => ItemControlsPanel.Actions(Controls());

    private IReadOnlyList<ItemControl> Controls() => FocusSessionLayout.ControlsOf(Strings.Current, Snapshot.Session.Running, Toggle);

    // ---- layout ------------------------------------------------------------------------------

    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        if (_config.OnBase is null)
        {
            _face.InGauge(FocusSessionLayout.Gauge(_config));
        }
        else
        {
            _face.In(_config);
        }

        Paint();
    }

    /// <summary>The item or the gauge, from the snapshot.</summary>
    private void Paint()
    {
        if (_detached)
        {
            return;
        }

        var snapshot = Snapshot;
        var now = DateTimeOffset.Now;
        var locale = Strings.Current;
        var running = snapshot.Session.Running;
        if (_config.OnBase is null)
        {
            _face.ShowGauge(FocusSessionLayout.Fill(_config, snapshot, now, locale), Controls());
        }
        else
        {
            _face.Show(FocusSessionLayout.Item(_config, snapshot, now, locale, Controls()), new ItemDraw([], FocusSessionLayout.Shape));
        }

        var clock = FocusSessionLayout.Clock(_config, snapshot, now);
        AutomationProperties.SetName(this, running ? FocusSessionStr.Panels_Focus_Left.Format(("time", clock)) : FocusSessionRules.Length(_config.Minutes));
        AutomationProperties.SetHelpText(this, FocusSessionLayout.Status(_config, snapshot, locale));

        // [S-4422] The second tick only while it runs.
        // The flag first: Subscribe calls back at once, into this method.
        if (running && !_ticking && _ticker is not null)
        {
            _ticking = true;
            _seconds = _ticker.Subscribe(TimeSpan.FromSeconds(1), Paint);
        }
        else if (!running && _ticking)
        {
            _ticking = false;
            _seconds?.Dispose();
            _seconds = null;
        }
    }

    // ---- input -------------------------------------------------------------------------------

    private bool Inert => _detached || _surface?.EditMode == true;

    private void Toggle()
    {
        if (Inert)
        {
            return;
        }

        if (_lease is null)
        {
            // A debug render: the made-up session flips, nothing else does.
            _preview = _preview with { Session = _preview.Session.Running ? FocusSessionState.Idle : FocusSessionRules.Start(DateTimeOffset.Now, _config.Minutes) };
            Lay();
            return;
        }

        if (_host.Focus.Snapshot.Session.Running)
        {
            _host.Focus.End();
        }
        else
        {
            _host.Focus.Start(_config.Minutes, _config.DoNotDisturb);
        }
    }

    /// <summary>[S-4421] Five minutes longer or shorter, saved: the widget's own length.</summary>
    private void StepLength(int direction)
    {
        if (Inert || Snapshot.Session.Running)
        {
            return;
        }

        var next = FocusSessionRules.Step(_config.Minutes, direction);
        if (next == _config.Minutes)
        {
            return;
        }

        _config.Minutes = next;
        _surface?.RequestSave();
        Lay();
    }

    private void OnPointerEntered(object sender, PointerRoutedEventArgs args)
    {
        if (_lease is not null)
        {
            _host.Focus.Refresh();
        }
    }

    /// <summary>[S-4427] Space or Enter starts or ends; Up/+ and Down/− change the length while idle.</summary>
    public bool HandleKey(WidgetKey key)
    {
        switch (key)
        {
            case WidgetKey.Space or WidgetKey.Enter:
                Toggle();
                return !Inert;

            case WidgetKey.Up or WidgetKey.Plus or WidgetKey.Right:
                StepLength(+1);
                return !Inert && !Snapshot.Session.Running;

            case WidgetKey.Down or WidgetKey.Minus or WidgetKey.Left:
                StepLength(-1);
                return !Inert && !Snapshot.Session.Running;

            default:
                return false;
        }
    }

    public bool WantsKeys => !Inert;

    private void OnChanged() => Lay();

    private void OnLanguage(Locale locale) => Lay();
}
