using Microsoft.UI.Dispatching;
using Themia.App.Services;
using Themia.App.Services.Devices;
using Themia.App.Services.Toggles;
using Themia.App.Services.Web;
using Themia.Core.Files;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell;

/// <summary>
/// [S-13707] [S-13708] The host of a desktop icon drawn where nothing acts through it: Add icon's icons and a
/// placement's icons under the pointer. A preview card's host (<see cref="IsPreview"/>: the icon takes no gesture itself), but
/// the desktop it reads is <paramref name="desk"/>: the page's, or the desktop's own for a placement.
/// </summary>
internal sealed class IconPreviewHost(IWidgetHost inner, IDesktopItems desk, ThingFeeds things) : IWidgetHost
{
    public Ticker Ticker => inner.Ticker;

    public DispatcherQueue Dispatcher => inner.Dispatcher;

    public IShellLauncher Launcher => inner.Launcher;

    /// <summary>The icon acts on nothing itself: the page (or the placement) has its press, its drag and its keys.</summary>
    public bool IsPreview => true;

    /// <summary>[S-23460] What a drive's, a device's or a network's icon shows is this PC's, as it will be once placed (a render's made-up feeds are nobody's).</summary>
    public bool ShowsThisPc => things.Live;

    public bool ShowAccounts() => false;

    public IReadOnlyList<Themia.App.Services.Accounts.AccountInfo> AccountsWith(FeatureId feature) => inner.AccountsWith(feature);

    public IReadOnlyList<Themia.App.Services.Accounts.AccountInfo> AccountsSwitchedOff(FeatureId feature) => inner.AccountsSwitchedOff(feature);

    public IRecycleBin RecycleBin => inner.RecycleBin;

    public IPowerBackend Power => inner.Power;

    public IQuickToggles Toggles => inner.Toggles;

    public IWeatherAnswers Weather => inner.Weather;

    public IDevicePlace Place => inner.Place;

    public IQuoteAnswers Quotes => inner.Quotes;

    public IRateAnswers Rates => inner.Rates;

    public IFeedAnswers Feeds => inner.Feeds;

    public Themia.App.Services.Office.IOfficeSource? Office => inner.Office;

    public Themia.App.Services.Mail.IMailSource? Mail => inner.Mail;

    public Themia.App.Services.Tasks.ITaskSource? Tasks => inner.Tasks;


    public ISystemFeeds? System => inner.System;

    public IDrives Drives => things.Drives;

    public IDeviceBatteries DeviceBatteries => things.Batteries;

    public IBluetoothDevices Bluetooth => things.Bluetooth;

    public INetworkLinks Networks => things.Networks;

    public IAudioOutputs Audio => inner.Audio;

    public IBrightness Brightness => inner.Brightness;

    public IMediaSessions Media => inner.Media;

    public IAudioCapture Loopback => inner.Loopback;

    public IClipboardHistory? ClipboardHistory => inner.ClipboardHistory;

    public IAlarms? Alarms => inner.Alarms;

    public IFocusSession Focus => inner.Focus;

    public INotifications Notifications => inner.Notifications;

    public INotes? Notes => inner.Notes;

    public INotes? Drawings => inner.Drawings;

    public IHabitLists? Habits => inner.Habits;

    public IScreenTimeSource? ScreenTime => inner.ScreenTime;

    public IGalleries? Gallery => inner.Gallery;

    public bool CopyText(string text) => false;

    public IFileIcons FileIcons => inner.FileIcons;

    public IDesktopItems DesktopItems => desk;

    public IDisplayViews Views => inner.Views;

    public IFileClipboard FileClipboard => inner.FileClipboard;

    public IFolders Folders => inner.Folders;

    public IShellFileOps FileOps => inner.FileOps;

    public IExplorerMenus ExplorerMenus => inner.ExplorerMenus;

    public IRecentItems RecentFiles => inner.RecentFiles;

    public IAppLayouts AppLayouts => inner.AppLayouts;

    public IVideoStreams Streams => inner.Streams;

    public IInstalledApps InstalledApps => inner.InstalledApps;

    public IconTint? IconTint => inner.IconTint;

    public IFavicons Favicons => inner.Favicons;
}
