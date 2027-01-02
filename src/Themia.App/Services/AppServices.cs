using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// The few services a widget view needs but cannot be handed.
/// <para>
/// Widget views are built by the catalogue from a <c>WidgetId</c> alone, so there is no place to
/// inject into. The ticker is passed through <c>IWidgetView.Attach</c> because every widget needs
/// it; these are here because only a few widgets do, and threading them through every signature for
/// that would be worse than one explicit lookup.
/// </para>
/// <para>
/// Every one is a single shared instance, so however many mail or calendar widgets are on the
/// desktop there is one sync, one cache and one rate-limit budget per account.
/// </para>
/// </summary>
internal static class AppServices
{
    /// <summary>
    /// Themia's own accounts and every authorized request made for them — the seam mail, calendar,
    /// contacts and tasks are built on. Null before the host has
    /// started (and in a debug render). See <see cref="Accounts.AccountService"/>.
    /// </summary>
    public static Accounts.AccountService? Accounts { get; internal set; }

    /// <summary>
    /// [S-2600] The offline sync store and the widgets' needs across every view. Null before the host
    /// has started; detached (reads and writes nothing) in a debug render.
    /// </summary>
    public static Sync.SyncHost? Sync { get; internal set; }

    /// <summary>[S-2661] The feeds every Rss widget reads, kept fresh in the background. Null before the host has started.</summary>
    public static Web.FeedSync? Feeds { get; internal set; }

    /// <summary>[S-2663] The weather readings, forecasts and quotes every widget reads, kept fresh in the background. Null before the host has started (and in a debug render).</summary>
    public static Web.WebSync? WebSync { get; internal set; }

    /// <summary>
    /// [S-459] Where screen-time widgets read from: the host's one tracker. Null before the host has started.
    /// </summary>
    public static IScreenTimeSource? ScreenTime { get; internal set; }

    /// <summary>
    /// [S-3300] [S-24550] The links: what the widgets shown on every display point at and have picked, shared between
    /// them. In memory only, UI thread only. Null before the host has started (a debug render's host
    /// has a board of its own).
    /// </summary>
    public static Themia.Core.Links.LinkBoard? Links { get; internal set; }

    /// <summary>
    /// [S-2500] Where every system widget (meters, GPU, the detail widgets) gets its figures: the
    /// host's one <see cref="SystemData.SystemHub"/>, on the shared ticker. A debug render sets its own.
    /// Null before the host has started.
    /// </summary>
    public static SystemData.SystemHub? System { get; internal set; }

    /// <summary>
    /// [S-4655] Where every drive widget gets the drives: the host's one walk (<see cref="Themia.App.Services.Drives.DriveService"/>);
    /// a debug render on the sample machine sets the sample's ([S-11802]).
    /// </summary>
    public static Themia.Sdk.WinUI.IDrives Drives
    {
        get => _drives ?? Themia.App.Services.Drives.DriveService.Shared;
        internal set => _drives = value;
    }

    private static Themia.Sdk.WinUI.IDrives? _drives;

    /// <summary>[S-20504] The device lists the settings pages offer: this PC's; a debug render on the sample machine sets the sample's.</summary>
    public static OfferedLists Lists { get; internal set; } = OfferedLists.ThisPc;

    /// <summary>
    /// [S-3410] Where every gallery widget gets its pictures: the host's one <see cref="GalleryService"/>
    /// (shared sources, decoded pictures, each widget's slide). A debug render sets its own. Null
    /// before the host has started.
    /// </summary>
    public static GalleryService? Gallery { get; internal set; }

    /// <summary>
    /// [S-1458] The app's one clipboard history, kept while any view holds a Clipboard widget. Null
    /// before the host has started (and in a debug render, whose PNGs must never carry the clipboard).
    /// </summary>
    public static ClipboardHistoryService? Clipboard { get; internal set; }

    /// <summary>[S-4623] The app's one alarm service: what each alarm is doing, snooze and dismiss. Null before the host has started (and in a debug render).</summary>
    public static AlarmService? Alarms { get; internal set; }

    /// <summary>
    /// [S-546] Where Mail widgets read from: the host's one <see cref="Mail.MailService"/>.
    /// Null before the host has started.
    /// </summary>
    public static Mail.IMailSource? Mail { get; internal set; }

    /// <summary>
    /// [S-1411] Open the app-layout editor on the shortcut with this id (a shortcut's id is its own,
    /// unique across widgets). Null where there is no host (a debug render).
    /// </summary>
    public static Action<string>? EditAppLayout { get; internal set; }

    /// <summary>
    /// [S-591] Where Tasks widgets read and write: account task lists and the lists kept on this PC.
    /// The host's one <see cref="Tasks.TaskService"/>.
    /// </summary>
    public static Tasks.TaskService? Tasks { get; internal set; }

    /// <summary>
    /// [S-1420] The habit lists kept on this PC, shared by every Habits widget and its settings: the
    /// host's one pool.
    /// </summary>
    public static Habits.HabitPool? Habits { get; internal set; }

    /// <summary>
    /// [S-1348] The notes kept on this PC, shared by every Notes widget and its settings: the host's
    /// one pool over <c>notes\</c> beside the state file.
    /// </summary>
    public static Notes.NotePool? Notes { get; internal set; }

    /// <summary>[S-24565] The scratchpad's drawings kept on this PC: the same pool over <c>drawings\</c> beside the state file.</summary>
    public static Notes.NotePool? Drawings { get; internal set; }

    /// <summary>
    /// [S-2851] Windows' location for the widgets that use it: the host's one service, started only
    /// while a widget's Use my location is on. Null in a debug render, which never asks Windows.
    /// </summary>
    public static DeviceLocationService? DeviceLocation { get; internal set; }

#if DEBUG
    /// <summary>Debug renders only: the device location a render draws (the menu's lines, the waiting card), in place of Windows'.</summary>
    internal static Themia.Core.Model.DeviceLocation? DebugDeviceLocation { get; set; }
#endif

    /// <summary>[S-25005] What a fence's page asks of the desktop about its rules: the host's; null where there is none (a render without a stand-in).</summary>
    public static Themia.Sdk.WinUI.IFenceSorting? FenceSorting { get; internal set; }

    /// <summary>[S-2853] The device location as the widgets see it now: the service's, Off where there is none.</summary>
    public static Themia.Core.Model.DeviceLocation DeviceLocationNow
#if DEBUG
        => DebugDeviceLocation ?? DeviceLocation?.Current ?? Themia.Core.Model.DeviceLocation.Off;
#else
        => DeviceLocation?.Current ?? Themia.Core.Model.DeviceLocation.Off;
#endif

    /// <summary>
    /// [S-2118] Every display's blurred wallpaper, over Windows' wallpaper (the host's) or a stand-in
    /// picture (a debug render's, <c>RenderWallpaper.Use</c>). Null where there is none: the cards then
    /// draw without the blur ([S-2111]).
    /// </summary>
    public static Shell.Backdrops? Backdrops { get; internal set; }

    /// <summary>[S-24434] Which of the views' background images cannot be shown.</summary>
    public static Wallpaper.PictureFiles PictureFiles { get; } = new();
}
