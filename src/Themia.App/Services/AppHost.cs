using Microsoft.UI.Dispatching;
using Themia.App.Interop;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.SystemData;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// Owns everything with a lifetime: the persisted state, the widget windows, the shared ticker and
/// the hidden command window. There is exactly one, created on the UI thread, and it is the only writer of
/// <see cref="State"/> — widgets and windows mutate through the methods here so every change goes
/// through one save path.
/// </summary>
internal sealed partial class AppHost : IDisposable
{
    private const string Scope = "host";

    private readonly DispatcherQueue _dispatcher;
    private readonly AppStateStore _store;

    /// <summary>[S-41] The live state's saves: asked for by every change, taken on this thread once they pause.</summary>
    private readonly StateWriter _writer;

    /// <summary>[S-41] The writer's quiet time (<see cref="StateWriter.SaveDelay"/>), restarted by every asked-for save.</summary>
    private readonly DispatcherQueueTimer _saveTimer;

    /// <summary>[S-24535] The pointer rests on what it points at.</summary>
    private readonly HeldTimer _linkRest;
    private readonly List<DesktopWindow> _windows = [];
    private readonly CommandWindow _command = new();

    /// <summary>[S-458] The screen-time tracker, from <see cref="Start"/> to <see cref="Dispose"/>.</summary>
    private ScreenTimeService? _screenTime;

    private readonly Mail.MailService _mail;
    private readonly Office.AccountOfficeSource _office;
    private readonly SystemData.SystemHub _system;
    private readonly GalleryService _gallery;
    private readonly ClipboardHistoryService _clipboard = new();

    /// <summary>[S-2851] Null for a detached state (a debug render).</summary>
    private DeviceLocationService? _deviceLocation;
    private bool _editMode;
    private bool _disposed;

    /// <summary>[S-2116] Windows' wallpaper, the backdrops' source; null until the surfaces start.</summary>
    private Wallpaper.WindowsWallpaper? _wallpaper;

    public AppHost(DispatcherQueue dispatcher, AppStateStore store, AppState state)
    {
        _dispatcher = dispatcher;
        ReleaseSweep.Busy = () => _editMode;
        _store = store;
        State = state;

        // [S-41] Saves are taken here, on the UI thread that changes the state, and written off it by the store.
        _saveTimer = dispatcher.CreateTimer();
        _saveTimer.Interval = StateWriter.SaveDelay;
        _saveTimer.IsRepeating = false;
        _saveTimer.Tick += OnSaveTimer;
        _writer = new StateWriter(state, store, ArmSave);
        _scaled = new ScaledArrangements(() => FenceShows);
        _everyView = EveryView.Of(state);
        _iconsDoubled = DesktopHomes.Doubled(state);
        NoteHomes(state);
        Ticker = new Ticker(dispatcher);

        // [S-2500] One hub for every system widget, for the app's lifetime, on the shared ticker.
        _system = new SystemData.SystemHub(Ticker, dispatcher);
        AppServices.System = _system;

        // [S-3410] One gallery service: shared picture sources, decoded pictures and each widget's slide.
        _gallery = new GalleryService(Ticker, dispatcher);
        AppServices.Gallery = _gallery;

        // [S-3300] The links, before any surface builds a card that joins them.
        _linkRest = new HeldTimer(dispatcher, static () => AppServices.Links?.Settle());
        AppServices.Links = new Themia.Core.Links.LinkBoard(() => _linkRest.Start(Themia.Core.Links.LinkBoard.Rest));

        // [S-24536] What is pointed at under a menu is not what the menu's pointer means.
        ItemMenu.Opened = static () => AppServices.Links?.LetGo();

        // [S-1109] The language before anything with text is built, and before the surfaces subscribe.
        StartLanguage();

        // [S-3770] [S-3780] The shared regional formats and update cadences, before any widget or sync reads them.
        StartRegion();

        // [S-24430] [S-19951] Every desktop icon in its view's icon size and layout, or its fence's, before any sizing is read or any icon drawn.
        DressIcons();
        // [S-20060] And the app-wide fill, which says what a widget of the app's look stands on.
        WidgetGrounds.Apply(State.Design.Background);

        // [S-820] The appearance engine runs before anything is built from a brush, and first on
        // every state change — subscribed before any surface — so the surfaces relayout against the
        // new theme, accent, font and text size. A Windows theme or accent change re-runs the same
        // path, which is how "use system setting" and the Windows accent follow Windows live.
        Shell.DesignApplier.Apply(state.Design);
        StateChanged += _ => Shell.DesignApplier.Apply(State.Design);
        Shell.DesignApplier.Watch(dispatcher, () => StateChanged?.Invoke(StateChange.All));

        // Beside the state file, so a portable or test state path takes its accounts with it.
        Accounts = new Accounts.AccountService(dispatcher, Themia.Core.Accounts.AccountStore.PathBeside(store.Path));
        AppServices.Accounts = Accounts;

        // [S-2600] The offline store every sync service reads and writes, and what every view's
        // widgets need from it ([S-2608]). A detached state (a debug render) gets a detached store.
        Sync = Services.Sync.SyncHost.Open(dispatcher, store.Persists ? Services.Sync.SyncHost.DirectoryFor(store.Path) : null);
        AppServices.Sync = Sync;
        // [S-2851] Windows' location, asked for only while a widget uses it; never for a detached state
        // (a debug render must not prompt for or read the location). A change of what it gives is a
        // change every card, the sync and the menu follow, as a state change.
        if (store.Persists)
        {
            _deviceLocation = new DeviceLocationService(dispatcher);
            AppServices.DeviceLocation = _deviceLocation;
            _deviceLocation.SetWanted(Themia.Core.Widgets.DeviceLocationInterest.Of(state));
            StateChanged += _ => _deviceLocation.SetWanted(Themia.Core.Widgets.DeviceLocationInterest.Of(State));
            _deviceLocation.Changed += () => StateChanged?.Invoke(StateChange.All);

            // [S-23822] Windows places the device by its network: back, it is asked again.
            Sync.NetworkAvailable += _deviceLocation.LookAgain;
        }

        Sync.SetInterests(Themia.Core.Sync.SyncInterests.From(state, AppServices.DeviceLocationNow));
        StateChanged += _ => Sync.SetInterests(Themia.Core.Sync.SyncInterests.From(State, AppServices.DeviceLocationNow));

        // [S-2513] The system hub reads what every view's system widgets need from the start, so a
        // view switched to shows its charts with their history and its details already read.
        _system.SetInterests(Themia.Core.SystemData.SystemInterests.From(state, SystemDrive.Root));
        StateChanged += _ => _system.SetInterests(Themia.Core.SystemData.SystemInterests.From(State, SystemDrive.Root));

        // [S-1458] One clipboard history, kept while any view holds a Clipboard widget, on screen or
        // not. Never for a detached state (a debug render): its PNGs must not carry the clipboard.
        if (store.Persists)
        {
            AppServices.Clipboard = _clipboard;
            _clipboard.SetWanted(Themia.Core.Widgets.ClipboardInterest.Capacity(state));
            StateChanged += _ => _clipboard.SetWanted(Themia.Core.Widgets.ClipboardInterest.Capacity(State));
        }

        // [S-2607] Signing out takes the account's synced data with it.
        Accounts.SignedOut += Sync.Purge;

        // [S-546] One mail service for every Mail widget, on the shared ticker.
        _mail = new Mail.MailService(Accounts, Ticker, Sync);
        AppServices.Mail = _mail;

        // [S-588] [S-2630] One calendar and contacts source for every widget, synced through the store.
        _office = new Office.AccountOfficeSource(Accounts, Sync, Ticker);
        Office.OfficeSources.Current = _office;

        // [S-3550] settings › Accounts on every display reads one set of forms and flows.
        AccountsMenu = new Themia.App.Services.Accounts.AccountsMenuHost(dispatcher);
        AccountsMenu.Changed += () => SettingsOutdated?.Invoke();

        // [S-3570] [S-3575] settings › General, its Licence tab and its Data section: one licence menu, one settings file,
        // and what their lines started said under them, the same on every display.
        SettingsOutcomes.Changed += () => SettingsOutdated?.Invoke();
        LicenceMenu = new Licensing.LicenceMenu(License, SettingsOutcomes);
        LicenceMenu.Changed += () => SettingsOutdated?.Invoke();
        LicenceMenu.Bought += OnProBought;
        License.Changed += () => SettingsOutdated?.Invoke();
        License.TurnedPro += OnTurnedPro;
        Backup = new SettingsBackup(this, SettingsOutcomes);
        Backups.Changed += () => OnUi(SettingsAreOutdated);
        AppServices.PictureFiles.Changed += OnPictureFile;
        AppServices.EditAppLayout = ShowLayoutEditor;

        // [S-591] One task service for every widget. The task lists kept on this PC live beside the
        // state file, as the accounts do.
        AppServices.Tasks = new Tasks.TaskService(
            new Tasks.AccountTaskRemote(Accounts),
            new Tasks.LocalTaskPool(new Themia.Core.Tasks.LocalTaskStore(Themia.Core.Tasks.LocalTaskStore.PathBeside(store.Path))),
            Ticker,
            Sync);

        // [S-1420] The habit lists every Habits widget shares, beside the state file like the tasks.
        AppServices.Habits = new Habits.HabitPool(new Themia.Core.Habits.HabitListStore(Themia.Core.Habits.HabitListStore.PathBeside(store.Path)));

        // [S-1340] The notes every Notes widget shares, in notes\ beside the state file.
        AppServices.Notes = new Notes.NotePool(new Themia.Core.Notes.NoteStore(Themia.Core.Notes.NoteStore.DirectoryBeside(store.Path)));

        // [S-24565] The drawings every Scratchpad widget shares, in drawings\ beside the state file.
        AppServices.Drawings = new Notes.NotePool(Themia.Core.Notes.NoteStore.Drawings(store.Path));
    }

    /// <summary>
    /// [S-24566] The drawings a file kept in its widgets go to the drawings' own store before the state without them is saved. Any the disk
    /// refuses now stay in memory for its next try, and the file they came from is kept beside the new one ([S-24051]).
    /// </summary>
    internal void TakeDrawings(IReadOnlyList<Themia.Core.Storage.KeptDrawing> drawings)
    {
        if (drawings.Count == 0 || AppServices.Drawings is not { } pool)
        {
            return;
        }

        // What the title bar said over it: the user's word, else the widget's own name.
        var kind = ModuleCatalog.TryFind("scratchpad", out var pad) ? pad.Label.Text() : string.Empty;
        var kept = drawings.Count(d => pool.Adopt(d.Id, d.Title ?? kind, d.Content));
        Log.Info(Scope, $"{kept} of {drawings.Count} drawing(s) moved out of the settings");
        if (kept == drawings.Count)
        {
            SaveSoon();
        }
    }

    /// <summary>
    /// [S-24714] What a file of Themia 1 brings beside the settings goes to the stores of its own: its task lists, habits, notes, the drawings of its
    /// scratchpads as pictures and its screen time. What is there already stays as it is, so the same file imported twice adds nothing twice.
    /// </summary>
    private void TakeThemiaOne(Themia.Core.Storage.ThemiaOneData old)
    {
        AppServices.Tasks?.Local.Take(old.TaskLists);
        AppServices.Habits?.Take(old.HabitLists);
        _screenTime?.TakeOlder(old.ScreenTime);

        var kind = ModuleCatalog.TryFind("notes", out var notes) ? notes.Label.Text() : string.Empty;
        foreach (var note in old.Notes)
        {
            AppServices.Notes?.Adopt(note.Id, note.Title.Length > 0 ? note.Title : kind, note.Content);
        }

        foreach (var picture in old.Pictures)
        {
            try
            {
                picture.Save();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Error(Scope, $"could not keep a drawing of Themia 1 at {picture.Path}", ex);
            }
        }

        Log.Info(Scope, $"took over from Themia 1: {old.TaskLists.Count} task list(s), {old.HabitLists.Count} habit list(s), {old.Notes.Count} note(s), {old.Pictures.Count} drawing(s), {old.ScreenTime?.Days.Count ?? 0} day(s) of screen time");
    }

    public AppState State { get; }

    public Ticker Ticker { get; }

    /// <summary>Themia's own accounts, shared by every widget that reads from one.</summary>
    public Accounts.AccountService Accounts { get; }

    /// <summary>[S-2600] The offline sync store and what the widgets need from it.</summary>
    public Services.Sync.SyncHost Sync { get; }

    /// <summary>
    /// Raised when anything that affects rendering changed, with what changed ([S-15660]: <see cref="StateChange.All"/> when
    /// it is not known). Windows re-read <see cref="State"/>.
    /// </summary>
    public event Action<StateChange>? StateChanged;

    /// <summary>Raised when edit mode is entered or left.</summary>
    public event Action<bool>? EditModeChanged;

    public bool EditMode => _editMode;

    /// <summary>The live widget surfaces, one per display. Used by Settings to offer a per-display view.</summary>
    public IReadOnlyList<DesktopWindow> Surfaces => _windows;

    /// <summary>Copy / cut / paste buffer, shared by every surface so widgets move between displays.</summary>
    public WidgetClipboard Clipboard { get; } = new();

    /// <summary>[S-1580] The widgets the edit commands act on: one or many, from one view.</summary>
    public WidgetSelection Selection { get; } = new();

    public event Action? SelectionChanged;

    /// <summary>[S-1580] Select exactly this widget, or nothing for null.</summary>
    public void Select(string? widgetId)
        => ChangeSelection(Selection.Set(widgetId is null ? null : Find(widgetId)?.View.Id, widgetId));

    /// <summary>[S-1580] Ctrl+click: add the widget to the selection, or take it out.</summary>
    public void ToggleSelect(string widgetId)
    {
        if (Find(widgetId) is var (view, _))
        {
            ChangeSelection(Selection.Toggle(view.Id, widgetId));
        }
    }

    /// <summary>[S-1581]/[S-1582] Select exactly these widgets of one view (a lasso, Ctrl+A).</summary>
    public void SelectMany(string viewId, IEnumerable<string> ids)
        => ChangeSelection(Selection.Replace(viewId, ids));

    private void ChangeSelection(bool changed)
    {
        if (changed)
        {
            SelectionChanged?.Invoke();
        }
    }

    /// <summary>
    /// Locate a widget by id across every view: its view and its shared part (its box is a layout's,
    /// <see cref="Arrangement.Find"/>). Returns null when it no longer exists.
    /// </summary>
    public (ViewState View, ViewWidget Widget)? Find(string? widgetId)
    {
        if (string.IsNullOrEmpty(widgetId))
        {
            return null;
        }

        foreach (var view in State.Views)
        {
            foreach (var widget in view.Widgets)
            {
                if (widget.Id == widgetId)
                {
                    return (view, widget);
                }
            }
        }

        return null;
    }

    // -----------------------------------------------------------------------------------------
    // Lifetime
    // -----------------------------------------------------------------------------------------

    public void Start()
    {
        // [S-1063] Ask the Store (packaged only) while the surfaces are built.
        License.Start();
        StartUpdates();

        _command.EditModeToggleRequested += () => SetEditMode(!_editMode);
        _command.SettingsRequested += OpenSettingsOnStart;
        _command.AddWidgetRequested += OpenAddMenu;

        // [S-848] Listening before the first surface is built, so a taskbar or display change that
        // lands during startup (autostart at logon, before Explorer has docked the taskbar) is heard.
        _command.DisplaysChanged += RequestDisplayPass;

        // [S-24765] What brings a display back without always saying so: a wake, an unlock, the screens lit again.
        _command.Resumed += RequestDisplayPass;
        _command.SessionUnlocked += RequestDisplayPass;
        _command.DisplaysLit += OnDisplaysLitForPass;
        _command.DevicesChanged += OnDevicesChanged;

        // [S-1011] The session unlock replays the unlock intro on every display.
        StartMotion();

        if (!_command.Create())
        {
            // Without it the hotkey and the second-launch route are both gone, and edit mode is
            // only reachable from a widget's right-click menu (Edit mode, [S-65], [S-1758]).
            Log.Error(Scope, "no command window; edit mode can only be reached from a widget's right-click menu");
        }

        // Show Desktop raises the desktop window above everything, including anything pinned below
        // it, and hides the rest by cloaking them. Without the controller the widgets vanish at the
        // one moment the user asked to see their desktop.
        DesktopZOrder.Start(_dispatcher);

        // [S-34a] What the controller hears from no WinEvent: a display change, an Explorer restart
        // (both DisplaysChanged), the session unlocked, the PC resumed. Each queues one fresh check.
        _command.DisplaysChanged += DesktopZOrder.Refresh;
        _command.SessionUnlocked += DesktopZOrder.Refresh;
        _command.Resumed += DesktopZOrder.Refresh;

        // [S-2118] Before the first surface is built: its cards ask for their display's backdrop.
        _wallpaper = new Wallpaper.WindowsWallpaper(_command);
        AppServices.Backdrops = new Shell.Backdrops(_wallpaper, _dispatcher);

        // [S-927] Before the first surface is built, so an autostart under a running game holds the
        // surfaces hidden instead of flashing every widget up and straight back down.
        StartGameMode();
        StartSight();
        StartPeek();

        // [S-459] Screen time is recorded whether or not a screen-time widget is on the desktop, so
        // the history is there the day one is added. Only the app starts it — never a debug render.
        _screenTime = ScreenTimeService.Start(
            _dispatcher,
            Path.Combine(Path.GetDirectoryName(_store.Path) ?? string.Empty, Themia.Core.Storage.ScreenTimeStore.FileName));
        AppServices.ScreenTime = _screenTime;

        // [S-2609] Syncs that waited for the network go as soon as it is back.
        Sync.Start();

        // [S-2665] [S-2666] Shelves of accounts no longer signed in (a crash between a sign-out and
        // its purge) go, only when the account list loaded whole.
        Sync.Vault.Sweep(() => Accounts.TrustedAccountIds);

        // [S-1300] [S-729] [S-2660] The feed, quote and weather widgets' last answers, from the sealed
        // store, drawn at once on a cold launch instead of "Loading". Before the syncs, so an answer
        // fresh for its real age is not asked again ([S-2662]), and before the windows, so the first
        // render finds them.
        Services.Web.NetworkCache.Persist(Sync.Vault);
        Services.Web.WeatherService.Persist(Sync.Vault);
        Services.Web.OnlineService.Persist(Sync.Vault);

        // [S-2661] [S-2663] The feeds, readings, forecasts and quotes of every web widget in every
        // view, kept fresh in the background. Only the app starts them, after the request guard
        // knows the user's choice and the caches are restored: never a debug render.
        AppServices.Feeds = new Web.FeedSync(Sync, Ticker);
        AppServices.WebSync = new Web.WebSync(Sync, Ticker);

        // [S-4623] Alarms ring whether or not a widget shows them, from the first moment.
        StartAlarms();

        // [S-5503] [S-5504] What the desktop shows, before the surfaces: Explorer's icons held hidden
        // or given back from an earlier run that could not.
        StartDesktop();

        // [S-890] Counted before the surfaces exist: a start that dies building them leaves its count.
        BeginStartGuard();

        ReconcileDisplays();

        // [S-884]/[S-890] Undo starts from the desktop as built; the start counts once it is laid out.
        AfterSurfacesBuilt();

        // Seed the file on a fresh profile so the starting layout survives a restart even if the
        // user never touches anything.
        _writer.SaveSoon();
#if GALLERY_EDITOR
        EditGalleryFromStart();
#endif
    }

    /// <summary>[S-41] A save was asked for: the quiet time starts again.</summary>
    private void ArmSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    /// <summary>[S-41] The changes paused: the state is taken now, on this thread, and handed to the store.</summary>
    private void OnSaveTimer(DispatcherQueueTimer timer, object args) => _writer.SaveNow();

    // -----------------------------------------------------------------------------------------
    // Lifetime, continued
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Close everything down and quit. Reachable from the edit bar, which is the only place it
    /// is offered: an app with no tray entry has no other chrome to hang it from.
    /// </summary>
    /// <param name="afterShutdown">
    /// Run once everything is closed and saved, just before the process exits — the uninstall's
    /// last steps ([S-1552]), which must not race the final save. Its failures are logged; the app
    /// exits regardless.
    /// </param>
    public void RequestExit(Func<Task>? afterShutdown = null)
    {
        _ = _dispatcher.TryEnqueue(async () =>
        {
            // Close the surfaces first, then flush. A widget that edits its own config — a note —
            // writes its last, unflushed keystrokes into the config on detach, so flushing before
            // tearing down persisted everything except the sentence the user had just typed.
            CloseSurfaces();

            try
            {
                // [S-42] The state as the closed surfaces left it, taken here and written.
                _saveTimer.Stop();
                await _writer.FlushAsync().ConfigureAwait(true);

                // [S-603] A task ticked on a list kept on this PC a moment before exit.
                if (AppServices.Tasks is { } tasks)
                {
                    await tasks.Local.FlushAsync().ConfigureAwait(true);
                }

                // [S-1420] A habit ticked a moment before exit.
                if (AppServices.Habits is { } habits)
                {
                    await habits.FlushAsync().ConfigureAwait(true);
                }

                // [S-1348] The last sentence typed, written into the pool by the widget's detach.
                if (AppServices.Notes is { } notes)
                {
                    await notes.FlushAsync().ConfigureAwait(true);
                }

                // [S-24565] The last stroke, likewise.
                if (AppServices.Drawings is { } drawings)
                {
                    await drawings.FlushAsync().ConfigureAwait(true);
                }

                // [S-2606] A change queued a moment before exit, and the last sync's shelves.
                await Sync.FlushAsync().ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "final save failed", ex);
            }

            Dispose();

            if (afterShutdown is not null)
            {
                try
                {
                    await afterShutdown().ConfigureAwait(true);
                }
                catch (Exception ex)
                {
                    Log.Error(Scope, "the last step before exit failed", ex);
                }
            }

            AppEnd.Exit(Microsoft.UI.Xaml.Application.Current);
        });
    }

    /// <summary>
    /// Detach every widget, so anything a widget was holding is written into the state before the
    /// state is written to disk. Safe to call twice: <see cref="Dispose"/> calls it again.
    /// </summary>
    private void CloseSurfaces()
    {
        foreach (var window in _windows)
        {
            window.CloseSurface();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _saveTimer.Stop();
        _saveTimer.Tick -= OnSaveTimer;
        StopDesktop();
        StopOutsideWatch();
        StopPlacementKeys();
        Notices.Disconnect();
        StopPeek();
        StopGameMode();
        StopSight();
        StopUpdates();
        _command.DisplaysChanged -= DesktopZOrder.Refresh;
        _command.SessionUnlocked -= DesktopZOrder.Refresh;
        _command.Resumed -= DesktopZOrder.Refresh;
        DesktopZOrder.Stop();
        AppServices.PictureFiles.Changed -= OnPictureFile;
        AppServices.Backdrops?.Dispose();
        AppServices.Backdrops = null;
        _wallpaper?.Dispose();
        Clipboard.Clear();
        AppServices.Mail = null;
        AccountsMenu.Dispose();
        AppServices.EditAppLayout = null;
        CloseLayoutEditor();
        _mail.Dispose();
        AppServices.DeviceLocation = null;
        _deviceLocation?.Dispose();
        Office.OfficeSources.Current = null;
        _office.Dispose();
        AppServices.Feeds?.Dispose();
        AppServices.Feeds = null;
        AppServices.WebSync?.Dispose();
        AppServices.WebSync = null;
        AppServices.Tasks?.Dispose();
        AppServices.Tasks = null;
        AppServices.Habits = null;
        AppServices.Notes = null;
        AppServices.Drawings = null;
        AppServices.Accounts = null;
        Accounts.SignedOut -= Sync.Purge;
        Accounts.Dispose();
        AppServices.Sync = null;
        Sync.Dispose();
        License.Dispose();
        StopAlarms();

        // [S-459] Accrues up to now and writes the history synchronously: the process is ending.
        AppServices.ScreenTime = null;
        _screenTime?.Dispose();
        _screenTime = null;

        CloseSurfaces();

        _windows.Clear();

        // After the surfaces: every card has left its board.
        ItemMenu.Opened = null;
        _linkRest.Stop();
        AppServices.Links = null;

        // After the surfaces: their views have let go, so this closes what the state still wanted.
        AppServices.System = null;
        _system.Dispose();
        AppServices.Gallery = null;
        _gallery.Dispose();
        AppServices.Clipboard = null;
        _clipboard.Dispose();

        Ticker.Dispose();
        _command.Dispose();
    }
}
