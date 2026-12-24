using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Drive;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21454] One drive on the meters' card (<see cref="MeterFrame"/>): what is free, its track, and what is free on the PC's other drives,
/// mapped by <see cref="DriveFacts"/>. The drives come from the host's one walk (<see cref="IDrives"/>), never read here.
/// </summary>
internal sealed partial class DriveView : Grid, IWidgetView, IWidgetOpens, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetContextActions, IWidgetInset, IWidgetCorners, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => _drive is { State: not DriveState.Missing } drive ? DriveModule.Opens(drive.Root, null)
        : Kind.Group is null ? DriveModule.Opens(_config.Drive, Path.GetPathRoot(Environment.SystemDirectory)) : null;

    private readonly MeterFrame _frame;

    /// <summary>[S-6913] What the view asks of the host: the launcher, the drives.</summary>
    private readonly IWidgetHost _widgetHost;

    private IWidgetSurface? _surface;
    private IDisposable? _watch;
    private DriveConfig _config = new();
    private DriveEntry? _drive;
    private DriveAnswer _answer;

    /// <summary>[S-11850] A sample's or a render's own drives, in place of the walk: the first is the one shown, none: not read yet.</summary>
    private IReadOnlyList<DriveEntry>? _held;

    /// <summary>[S-17420] What the config shows: its kind of drive, words and glyph.</summary>
    private OneDriveKind Kind => OneDriveKinds.Of(_config.Shows);

    public DriveView(IWidgetHost host)
    {
        _widgetHost = host;
        _answer = DriveAnswer.Reading(Strings.Current, Kind, _config.Drive);
        _frame = new MeterFrame(host, () => [_answer.Title, _answer.ShortTitle], this);
        Children.Add(_frame);
    }

    /// <summary>[S-20056] The body keeps the card's box and stands its words in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-20969] The plate under a figure that warns takes the card's corners ([S-11883]).</summary>
    public void ApplyCorners(CornerRadius corners) => _frame.Corners = corners;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        _watch?.Dispose();
        _watch = _widgetHost.Drives.Watch(ticker, Show);
        JoinLinks();
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as DriveConfig ?? new DriveConfig();
        _frame.Use(_config.Head);
        Show();
    }

    public void ApplySize(WidgetArea area) => _frame.Size(area);

    private void OnLanguage(Locale locale) => Show();

    /// <summary>[S-4670] [S-16646] The drive the config names, from the last walk; for a kind, the first of its kind there.</summary>
    private void Show()
    {
        var service = _widgetHost.Drives;
        var locale = Strings.Current;
        if (_held is { Count: 0 } || (_held is null && !service.HasValue))
        {
            Say(DriveAnswer.Reading(locale, Kind, _config.Drive));
            return;
        }

        var drives = _held ?? service.Drives;
        _drive = _held is { } held ? held[0] : DriveKindRules.Pick(Kind.Group, drives, _config.Drive, SystemDrive.Root);
        LinkDrive();
        Say(DriveAnswer.Of(locale, Kind, _drive, drives));
    }

    private void Say(DriveAnswer answer)
    {
        _answer = answer;
        _frame.Relabel();
        _frame.Show(DriveFacts.Of(Strings.Current, answer));
    }

    /// <summary>[S-20164] The title bar's own commands, then the drive's: Open, Eject where it can be taken out, Refresh.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
    {
        get
        {
            var actions = new List<WidgetAction>(_frame.Actions);
            if (_drive is { State: not DriveState.Missing } drive)
            {
                actions.Add(new(Glyphs.Folder, Str.WidgetsB_Disk_OpenInExplorer.Format(("drive", drive.Letter)), () => _widgetHost.Launcher.Open(drive.Root)));
                if (DriveRules.IsRemovable(drive))
                {
                    actions.Add(new(Glyphs.Usb, Str.Drives_Eject.Text(), () => _widgetHost.Launcher.Eject(drive.Root)));
                }

                actions.Add(DeskThingLines.Action(_widgetHost, DeskThings.Of(Strings.Current, drive)));
            }

            actions.Add(new(Glyphs.Refresh, Str.Common_Refresh.Text(), _widgetHost.Drives.Refresh));
            return actions;
        }
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _watch?.Dispose();
        _watch = null;
        LeaveLinks();
        _frame.Detach();
    }
}
