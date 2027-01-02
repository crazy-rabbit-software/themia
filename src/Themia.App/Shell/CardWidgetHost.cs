using Microsoft.UI.Dispatching;
using Themia.App.Services;
using Themia.App.Services.Toggles;
using Themia.App.Services.Web;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk;

namespace Themia.App.Shell;

/// <summary>
/// [S-6913] The host as a card's view sees it: the card's surface decides the ticker and whether it
/// is a preview; the launcher and settings › Accounts are the app's one of each. [S-11851] A card whose host
/// hands it a sample world (the add page's pictures) reads the sample PC's hub and its own gallery
/// service from it, never the app's, and copies nothing to the clipboard.
/// </summary>
internal sealed class CardWidgetHost(IWidgetCardHost card) : IWidgetHost
{
    public Ticker Ticker => card.Ticker;

    public DispatcherQueue Dispatcher { get; } = DispatcherQueue.GetForCurrentThread()
        ?? throw new InvalidOperationException("a widget card is built on the UI thread");

    public IShellLauncher Launcher => HostLauncher.Instance;

    public bool IsPreview => card.IsPreview;

    public IRecycleBin RecycleBin => HostRecycleBin.Instance;

    /// <summary>[S-1251] Inert unless the card is a real widget on the desktop.</summary>
    public IPowerBackend Power => card.IsPreview ? InertPowerActions.Instance : Win32PowerActions.Instance;

    public IQuickToggles Toggles => HostToggles.Instance;

    public IWeatherAnswers Weather => HostWeatherAnswers.Instance;

    public IDevicePlace Place => HostDevicePlace.Instance;

    public IQuoteAnswers Quotes => HostQuoteAnswers.Instance;

    public IRateAnswers Rates => HostRateAnswers.Instance;

    public IFeedAnswers Feeds => HostFeedAnswers.Instance;

    public Themia.App.Services.Office.IOfficeSource? Office => Themia.App.Services.Office.OfficeSources.Current;

    public Themia.App.Services.Tasks.ITaskSource? Tasks => Themia.App.Services.AppServices.Tasks;

    public Themia.App.Services.Mail.IMailSource? Mail => Themia.App.Services.AppServices.Mail;

    public ISystemFeeds? System => card.Samples is { } samples ? samples.System : AppServices.System;

    public IDrives Drives => card.Samples is { } samples ? samples.Drives : AppServices.Drives;

    public IDeviceBatteries DeviceBatteries => Themia.App.Services.Devices.DeviceBatteryService.Shared;

    public IBluetoothDevices Bluetooth => Themia.App.Services.Devices.BluetoothDeviceService.Shared;

    public INetworkLinks Networks => Themia.App.Services.Devices.NetworkLinkService.Shared;

    public IAudioOutputs Audio => HostAudioOutputs.Instance;

    public IBrightness Brightness => Themia.App.Services.Brightness.HostBrightness.Instance;

    public IMediaSessions Media => HostMediaSessions.Instance;

    /// <summary>[S-23906] The app's one capture, its frames thinned out while the card cannot be seen.</summary>
    public IAudioCapture Loopback { get; } = new HostAudioCapture(card.IsPreview ? null : card.Sight);

    public IClipboardHistory? ClipboardHistory => AppServices.Clipboard;

    public IAlarms? Alarms => AppServices.Alarms;

    public IFocusSession Focus => Themia.App.Services.Focus.HostFocusSession.Instance;

    public INotifications Notifications => Themia.App.Services.Notifications.HostNotifications.Instance;

    public INotes? Notes => AppServices.Notes;

    public INotes? Drawings => AppServices.Drawings;

    public IHabitLists? Habits => AppServices.Habits;

    public IScreenTimeSource? ScreenTime => AppServices.ScreenTime;

    public IGalleries? Gallery => card.Samples is { } samples ? samples.Gallery : AppServices.Gallery;

    public bool CopyText(string text) => !card.IsPreview && ClipboardWatcher.SetText(text);

    public IFileIcons FileIcons => Themia.App.Services.Files.HostFileIcons.Instance;

    /// <summary>[S-25016] The card's own answer, set by the card; a view with none (a page's, a picture's) has the app's.</summary>
    public Func<IconTint?>? CardTint { get; set; }

    public IconTint? IconTint => CardTint is { } own ? own() : Themia.Core.Widgets.IconTint.Of((DesignApplier.Current ?? card.Design).IconTint, null, DesignApplier.IsDark);

    /// <summary>[S-19345] The host's one listing; a card on a display reads a fence's cells on that display.</summary>
    public IDesktopItems DesktopItems => card is DesktopWindow surface ? surface.DeskItems : Themia.App.Services.Files.HostDesktopItems.Instance;

    /// <summary>[S-24621] The card's display's; a preview is on none.</summary>
    public IDisplayViews Views => card is DesktopWindow surface ? surface.Views : NoDisplayViews.Instance;

    public IFileClipboard FileClipboard => Themia.App.Services.Files.HostFileClipboard.Instance;

    public IFolders Folders => Themia.App.Services.Files.HostFolders.Instance;

    public IShellFileOps FileOps => Themia.App.Services.Files.HostFileOps.Instance;

    public IExplorerMenus ExplorerMenus => Themia.App.Services.Files.HostExplorerMenus.Instance;

    public IRecentItems RecentFiles => Themia.App.Services.Files.HostRecentItems.Instance;

    public IAppLayouts AppLayouts => HostAppLayouts.Instance;

    public IVideoStreams Streams => HostVideoStreams.Instance;

    public IInstalledApps InstalledApps => HostInstalledApps.Instance;

    public IFavicons Favicons => HostFavicons.Instance;

    /// <summary>[S-3558] settings › Accounts on the card's display.</summary>
    public bool ShowAccounts() => card.RequestAccounts();

    public IReadOnlyList<Themia.App.Services.Accounts.AccountInfo> AccountsWith(Themia.Sdk.FeatureId feature)
        => AppServices.Accounts?.WithFeature(feature) ?? [];

    /// <summary>[S-3567] The signed-in accounts with <paramref name="feature"/> switched off.</summary>
    public IReadOnlyList<Themia.App.Services.Accounts.AccountInfo> AccountsSwitchedOff(Themia.Sdk.FeatureId feature)
        => AppServices.Accounts is { } accounts ? Themia.Core.Accounts.AccountCategories.SwitchedOff(accounts.Accounts, feature) : [];
}
