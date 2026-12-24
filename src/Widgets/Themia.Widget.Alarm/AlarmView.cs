using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Core.Settings;
using Themia.Sdk.Bases;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Timers;
using Themia.Widget.Alarm;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4628]..[S-4630] One alarm (Karpo §106), [S-21520] on the timers' frame (<see cref="TimeFrameView"/>, <see cref="AlarmShown"/>): its
/// name in the title bar with its switch, its time, when it rings next, its week, or Snooze and Dismiss while it rings. What the
/// alarm is <i>doing</i> is the app's alarm service's ([S-4623]), which rings it whether or not this view exists. Several
/// alarms are several widgets.
/// </summary>
internal sealed partial class AlarmView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetKeys, IWidgetContextActions, IWidgetSizeAware, IWidgetInset, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => AlarmModule.Opens;

    /// <summary>[S-20056] The frame keeps the card's box and stands its words in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    private readonly TimeFrameView _frame;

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
        _frame = new TimeFrameView(host);
        _frame.Head.Titled(static () => AlarmStr.Alarm_Label.Text(), () => _config.Label, Rename);
        Children.Add(_frame);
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

        _frame.Attach(_surface);

        // [S-4630] "Today" becomes "Tomorrow" at midnight: the minute is the slowest tick that is right.
        _minute = ticker.Subscribe(TimeSpan.FromMinutes(1), Render);
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as AlarmConfig ?? new AlarmConfig();
        Lay();
    }

    public void ApplySize(WidgetArea area) => _frame.Size(area);

    private void OnLanguage(Locale locale)
    {
        _frame.Head.Relabel();
        Lay();
    }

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

    /// <summary>[S-4631] A title typed in the bar is the alarm's name, as long as one may be.</summary>
    private void Rename(string title) => _config.Label = title.Length <= AlarmConfig.MostName ? title : title[..AlarmConfig.MostName].TrimEnd();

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

    private TimeShown Shown()
        => AlarmShown.Of(Strings.Current, _config, Status(), _clock(), _host.Alarms?.Zone ?? TimeZoneInfo.Local, CalendarDays.FirstDay(RegionFormat.Current.WeekStart),
            new AlarmActs(() => Switch(!_config.On), Snooze, Dismiss));

    /// <summary>[S-4628] [S-20164] The title bar's own commands; then the card menu answers a ring too, and a snooze, and switches it.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Head.Actions, .. TimeFrameView.Actions(Shown())];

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

    // ---- the face ([S-21520]) -----------------------------------------------------------------

    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        _frame.Use(_config.Head);
        Render();
    }

    private void Render()
    {
        if (_detached)
        {
            return;
        }

        var shown = Shown();
        _frame.Show(shown);
        AutomationProperties.SetName(this, shown.Tooltip);
    }

    public void Detach()
    {
        _detached = true;
        _frame.Detach();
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
