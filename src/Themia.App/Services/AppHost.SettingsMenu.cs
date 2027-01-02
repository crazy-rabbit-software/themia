using Themia.App.Interop;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;

namespace Themia.App.Services;

/// <summary>
/// [S-3525] What the edit bar's settings menu shows that Windows owns (start with Windows), read
/// when a menu opens and never trusted from what Themia last wrote, and [S-5500] what the desktop
/// shows; every display's menu reads the one answer.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>[S-3550] What settings › Accounts reads and does, the same on every display.</summary>
    public Themia.App.Services.Accounts.AccountsMenuHost AccountsMenu { get; }

    /// <summary>[S-935] What Windows said of start with Windows when it was last read or changed, [S-23847] or what a click wants meanwhile; null until then.</summary>
    public AutostartStatus? StartupStatus => AutostartRules.Shown(_startupSaid, _startup?.Wanted);

    private AutostartStatus? _startupSaid;

    /// <summary>[S-23847] Its switch, made with the first click on it.</summary>
    private SwitchDriver? _startup;

    /// <summary>
    /// [S-3531] Something a settings menu shows that is not the state changed (what Windows said of
    /// start with Windows): the open menus show it. Raised on the UI thread.
    /// </summary>
    public event Action? SettingsOutdated;

    /// <summary>What an open settings page shows changed outside the state: it is drawn again.</summary>
    internal void SettingsAreOutdated() => SettingsOutdated?.Invoke();

    /// <summary>[S-24434] A view's background image came back, or went: the displays that show it read it again, and the page says how it stands.</summary>
    private void OnPictureFile(string path)
    {
        AppServices.Backdrops?.Forget(path);
        foreach (var surface in Surfaces)
        {
            surface.AskGroundAgain(path);
        }

        SettingsOutdated?.Invoke();
    }

    /// <summary>[S-3570] What settings › Licence reads and does, the same on every display.</summary>
    public Licensing.LicenceMenu LicenceMenu { get; }

    /// <summary>[S-3575] What settings › Back up &amp; reset does to the settings file.</summary>
    public SettingsBackup Backup { get; }

    /// <summary>[S-24985] The backups of the settings: whatever rewrites the whole layout saves one here first.</summary>
    public LayoutBackups Backups => _store.Backups;

    /// <summary>[S-3572] [S-3576] How what the settings' lines started went, said under each, on every display.</summary>
    public Themia.Core.Settings.SettingsOutcomes SettingsOutcomes { get; } = new();

    /// <summary>How many displays have their settings menu open.</summary>
    private int _settingsMenus;

    /// <summary>
    /// [S-3525] [S-3559] A display's settings menu opened: what Windows owns is read now, the
    /// accounts are followed, and [S-3572] the Store is asked for Pro's price.
    /// </summary>
    public void SettingsMenuOpened()
    {
        _settingsMenus++;
        Backups.Forget();
        ReadStartup();

        // [S-25086] The program that had the key may be gone.
        SyncPeekKey(again: true);
        AccountsMenu.Opened();
        LicenceMenu.Opened();
    }

    /// <summary>
    /// [S-3557] A display's settings menu closed; with the last one every account form empties,
    /// [S-3573] the refusal has been said, what stood under the lines goes.
    /// </summary>
    public void SettingsMenuClosed()
    {
        AccountsMenu.Closed();
        if (_settingsMenus == 0 || --_settingsMenus > 0)
        {
            return;
        }

        LicenceMenu.Closed();
        SettingsOutcomes.Clear();
    }

    /// <summary>
    /// [S-20660] Store how often <paramref name="row"/>'s source is asked, set on a widget's page for every widget it feeds. The
    /// sync hears it with the state; no card is laid out again, so the open pages are told ([S-3531]).
    /// </summary>
    public void SetRefresh(Themia.Sdk.CadenceRow row, int minutes)
    {
        Mutate(state => Themia.Core.Sync.UpdateCadence.Set(state.Preferences.Refresh, row, minutes), relayout: false);
        SettingsOutdated?.Invoke();
    }

    /// <summary>
    /// [S-24372] Store a format picked on a widget's page, for every widget that writes it. Text redraws where it stands
    /// ([S-3770]); the open pages are told ([S-3531]).
    /// </summary>
    public void SetFormat(Action<RegionPreferences> set)
    {
        Mutate(state => set(state.Preferences.Region), relayout: false);
        SettingsOutdated?.Invoke();
    }

    /// <summary>[S-936] Read start with Windows afresh: the user may have switched Themia off in Task Manager since.</summary>
    public async void ReadStartup()
    {
        try
        {
            AdoptStartup(await Autostart.ReadAsync().ConfigureAwait(true));
        }
        catch (Exception ex)
        {
            // An async void: nothing may escape.
            Log.Error(Scope, "reading the startup setting threw", ex);
        }
    }

    /// <summary>
    /// [S-933] [S-935] Turn start with Windows on or off; the switch shows it at once ([S-23847]), then what Windows reached.
    /// Windows' store is asked on this thread, one at a time.
    /// </summary>
    public void SetStartup(bool on)
    {
        _startup ??= new SwitchDriver("start with Windows", SwitchStartupAsync, () => _startupSaid?.WillStart, () => OnUi(() => SettingsOutdated?.Invoke()));
        _ = _startup.SetAsync(on);
    }

    /// <summary>Now where this is the UI thread, else posted to it: the switch's timer and answers come on any.</summary>
    private void OnUi(Action action)
    {
        if (_dispatcher.HasThreadAccess)
        {
            action();
        }
        else if (!_dispatcher.TryEnqueue(() => action()))
        {
            Log.Warn(Scope, "a change of what the settings show was not drawn: the dispatcher is shutting down");
        }
    }

    private Task<bool> SwitchStartupAsync(bool on)
    {
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        async void Set()
        {
            try
            {
                var status = await Autostart.SetAsync(on).ConfigureAwait(true);
                AdoptStartup(status);
                done.SetResult(status.WillStart == on);
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "changing the startup setting threw", ex);
                done.TrySetResult(false);
            }
        }

        // Not reached with the app closing: the switch gives up on its own.
        OnUi(Set);
        return done.Task;
    }

    /// <summary>
    /// [S-935] What Windows said, shown; the stored value follows a state that could be read. [S-2362] The open menus are
    /// drawn again only when it said something else: the read every opening makes found the same answer the last time.
    /// </summary>
    private void AdoptStartup(AutostartStatus status)
    {
        var changed = _startupSaid != status;
        _startupSaid = status;
        if (status.State != AutostartState.Unknown && State.Preferences.RunAtStartup != status.WillStart)
        {
            Mutate(s => s.Preferences.RunAtStartup = status.WillStart, relayout: false);
        }

        if (changed)
        {
            SettingsOutdated?.Invoke();
        }
    }
}
