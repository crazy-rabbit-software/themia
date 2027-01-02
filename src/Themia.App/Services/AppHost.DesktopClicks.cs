using Themia.App.Shell;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;

namespace Themia.App.Services;

/// <summary>[S-24967]..[S-24971] What the clicks on the desktop do: a double-click on its empty part, and how many clicks open an item.</summary>
internal sealed partial class AppHost
{
    /// <summary>[S-24969] The displays that show nothing now.</summary>
    private readonly HiddenDisplays _hidden = new();

    /// <summary>[S-24969] The way back was said once since Themia started.</summary>
    private bool _saidHidden;

    /// <summary>[S-24969] Whether a double-click hid everything on <paramref name="surface"/>'s display.</summary>
    internal bool HidesEverything(DesktopWindow surface) => !_peek.Up && _hidden.Hides(surface.Monitor.Id, State.ViewForMonitor(surface.Monitor.Id).Id);

    /// <summary>
    /// [S-24967] A double-click on the empty desktop of <paramref name="surface"/>, outside edit mode. What a double-click hid comes
    /// back with the next, whatever the setting says by then.
    /// </summary>
    internal void DesktopDoubleClicked(DesktopWindow surface)
    {
        var id = surface.Monitor.Id;
        if (HidesEverything(surface))
        {
            ShowEverything(id);
            return;
        }

        switch (State.Preferences.DesktopDoubleClick)
        {
            case DesktopDoubleClick.HideEverything:
                _hidden.Hide(id, State.ViewForMonitor(id).Id);
                ClearDeskSelection();
                SyncHidden();
                SayHidden(() => ShowEverything(id));
                break;
            case DesktopDoubleClick.HideIcons:
                var on = !DesktopViews.IconsOn(State, id);
                ShowDesktopIcons(id, on);
                if (!on)
                {
                    SayHidden(() => ShowDesktopIcons(id, on: true));
                }

                break;
            case DesktopDoubleClick.Open when State.Preferences.DesktopOpens.Length > 0:
                _ = OpenFromDesktopAsync(State.Preferences.DesktopOpens, State.Preferences.DesktopOpensWith);
                break;
        }
    }

    /// <summary>[S-24969] The display <paramref name="displayId"/> shows everything again.</summary>
    internal void ShowEverything(string displayId)
    {
        if (_hidden.Show(displayId))
        {
            SyncHidden();
        }
    }

    /// <summary>[S-24969] Something is put on the view <paramref name="viewId"/>, or is about to be: it is seen there ([S-24804]).</summary>
    private void ShowHiddenView(string viewId)
    {
        if (_hidden.ShowView(viewId))
        {
            SyncHidden();
        }
    }

    private void SyncHidden()
    {
        foreach (var surface in _windows.Where(w => w.IsAlive))
        {
            surface.SyncHidden();
        }
    }

    /// <summary>[S-24969] The first time since Themia started: how to bring it back.</summary>
    private void SayHidden(Action show)
    {
        if (_saidHidden)
        {
            return;
        }

        _saidHidden = true;
        Notices.Show(new Notice(NoticeKind.Info, Str.Desktop_Click_Hidden.Text())
        {
            Message = Str.Desktop_Click_HiddenBody.Text(),
            Key = "desktop-hidden",
            Action = new NoticeAction(Str.Desktop_Click_ShowAgain.Text(), show),
        });
    }

    /// <summary>[S-24970] Opened away from the UI thread, as an icon's target is ([S-24772]); one that does not open says so.</summary>
    private async Task OpenFromDesktopAsync(string target, string arguments)
    {
        const string key = "desktop-double-click";
        if (!_opening.Add(key))
        {
            return;
        }

        try
        {
            var outcome = await Task.Run(() => ShellLauncher.OpenProgram(target, arguments)).ConfigureAwait(true);
            if (outcome is LaunchOutcome.Opened or LaunchOutcome.Cancelled || _disposed)
            {
                return;
            }

            Log.Warn(Scope, $"what a double-click on the desktop opens did not open ({outcome})");
            Notices.Show(new Notice(NoticeKind.Info, NotOpenedText(outcome).Format(("name", LaunchTargets.DisplayName(null, target)))));
        }
        catch (Exception ex)
        {
            // Nobody awaits this: nothing may escape it.
            Log.Error(Scope, "opening from a double-click on the desktop failed", ex);
        }
        finally
        {
            _opening.Remove(key);
        }
    }

    /// <summary>[S-24971] Whether one click opens an item: the setting, or what Windows is set to.</summary>
    public bool OpensOnOneClick => State.Preferences.OpenItems switch
    {
        OpenItemsWith.SingleClick => true,
        OpenItemsWith.DoubleClick => false,
        _ => WindowsOpensOnOneClick,
    };

    /// <summary>[S-24971] File Explorer's "Single-click to open an item", as last read: at the start and whenever its options change.</summary>
    internal bool WindowsOpensOnOneClick { get; private set; } = Interop.DesktopNamespace.OpensOnOneClick();

    private void ReadWindowsClicks() => WindowsOpensOnOneClick = Interop.DesktopNamespace.OpensOnOneClick();
}
