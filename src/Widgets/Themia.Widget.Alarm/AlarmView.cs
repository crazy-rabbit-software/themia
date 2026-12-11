using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Alarm;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4628]..[S-4630] One alarm (Karpo §106), [S-18705] as one item on the base its Style picks (<see cref="AlarmFace"/>): its
/// name, what it is doing ("Weekdays", "Ringing"), its time, and its switch, or Snooze and Dismiss while it rings. What the
/// alarm is <i>doing</i> is the app's alarm service's ([S-4623]), which rings it whether or not this view exists. Several
/// alarms are several widgets.
/// </summary>
internal sealed partial class AlarmView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetKeys, IWidgetContextActions, IWidgetSizeAware
{
    /// <inheritdoc />
    public CardOpen? Opens => AlarmModule.Opens;

    private readonly ItemFace _face;

    private Ticker? _ticker;
    private IDisposable? _minute;
    private readonly IWidgetHost _host;
    private IWidgetSurface? _surface;
    private AlarmConfig _config = new();

    /// <summary>[S-2050] The clock the alarm reads (UTC): the real one, or a preview's sample moment.</summary>
    private Func<DateTime> _clock = static () => DateTime.UtcNow;

    private bool _detached;

    /// <summary>[S-11850] A sample's or a render's: what the alarm is doing, in place of the service's answer.</summary>
    private AlarmStatus? _previewStatus;

    public AlarmView(IWidgetHost host)
    {
        _host = host;
        _face = new ItemFace(host);
        Children.Add(_face);
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _detached = false;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        if (_host.Alarms is { } alarms)
        {
            alarms.Changed -= Render;
            alarms.Changed += Render;
        }

        // [S-4630] "Today" becomes "Tomorrow" at midnight: the minute is the slowest tick that is right.
        _minute = ticker.Subscribe(TimeSpan.FromMinutes(1), Render);
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as AlarmConfig ?? new AlarmConfig();
        Lay();
    }

    public void ApplySize(WidgetArea area) => _face.Size(area);

    private void OnLanguage(Locale locale) => Lay();

    private string WidgetId => _surface?.WidgetId ?? "preview";

    private AlarmStatus Status()
    {
        if (_previewStatus is { } preview)
        {
            return preview;
        }

        if (_host.Alarms is { } alarms)
        {
            return alarms.Status(WidgetId);
        }

        // No service (a debug render): what the plan alone says.
        var plan = _config.Plan;
        return plan.On ? new AlarmStatus(AlarmPhase.Set, AlarmSchedule.Next(plan, _clock(), TimeZoneInfo.Local)) : new AlarmStatus(AlarmPhase.Off);
    }

    // ---- actions ----------------------------------------------------------------------------

    private void Switch(bool on)
    {
        if (_detached || _config.On == on || (_surface?.IsPreview ?? false))
        {
            return;
        }

        _config.On = on;
        _surface?.RequestSave();
        _host.Alarms?.Sync();
        Render();
    }

    private void Snooze() => _host.Alarms?.Snooze(WidgetId);

    private void Dismiss() => _host.Alarms?.Dismiss(WidgetId);

    private IReadOnlyList<ItemControl> Controls(AlarmStatus status)
        => AlarmFace.ControlsOf(Strings.Current, status, _config, () => Switch(!_config.On), Snooze, Dismiss);

    /// <summary>[S-4628] [S-18690] The card menu answers a ring too, and a snooze, and switches it.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => ItemControlsPanel.Actions(Controls(Status()));

    // ---- keys ([S-4630]) ----------------------------------------------------------------------

    /// <summary>Space or Enter switch the alarm, or dismiss it while it rings or is snoozed; Escape lets go.</summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_detached || key is not (WidgetKey.Space or WidgetKey.Enter))
        {
            return false;
        }

        if (Status().Phase is AlarmPhase.Ringing or AlarmPhase.Snoozed)
        {
            Dismiss();
        }
        else
        {
            Switch(!_config.On);
        }

        return true;
    }

    /// <summary>S snoozes the alarm while it rings.</summary>
    public bool HandleText(char character)
    {
        if (_detached || char.ToUpperInvariant(character) != 'S' || Status().Phase != AlarmPhase.Ringing)
        {
            return false;
        }

        Snooze();
        return true;
    }

    // ---- the face ([S-18705]) -----------------------------------------------------------------

    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        _face.In(_config);
        Render();
    }

    private void Render()
    {
        if (_detached)
        {
            return;
        }

        var locale = Strings.Current;
        var status = Status();
        var item = AlarmFace.Item(locale, _config, status, _clock(), _host.Alarms?.Zone ?? TimeZoneInfo.Local, Controls(status));
        _face.Show(item, new ItemDraw([], AlarmFace.Shape));
        AutomationProperties.SetName(this, item.Tooltip);
    }

    public void Detach()
    {
        _detached = true;
        Strings.Changed -= OnLanguage;
        if (_host.Alarms is { } alarms)
        {
            alarms.Changed -= Render;
        }

        _minute?.Dispose();
        _minute = null;
        _ticker = null;
    }
}
