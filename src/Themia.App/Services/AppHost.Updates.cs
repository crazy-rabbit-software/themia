using Themia.App.Interop;
using Themia.Core.Diagnostics;
using Themia.Core.Shell;

namespace Themia.App.Services;

/// <summary>[S-24710] The update of a copy that runs all day (<see cref="StoreUpdates"/>), and leaving well when Windows closes Themia for one.</summary>
internal sealed partial class AppHost
{
    private StoreUpdates? _updates;
    private bool _leavingForUpdate;

    private void StartUpdates()
    {
        _command.ClosingForUpdate += OnClosingForUpdate;
        if (PackageIdentity.IsPackaged)
        {
            _updates = new StoreUpdates(_dispatcher, () => StoreUpdateRules.MayInstall(Moment()));
            _updates.Start();
        }
    }

    private void StopUpdates()
    {
        _command.ClosingForUpdate -= OnClosingForUpdate;
        _updates?.Dispose();
        _updates = null;
    }

    private UpdateMoment Moment() => new(
        TimeSpan.FromMilliseconds(Environment.TickCount64) - _began,
        _editMode,
        UserNotification.Query() is UserNotificationState.Busy or UserNotificationState.RunningD3DFullScreen or UserNotificationState.PresentationMode,
        _away,
        TimeSpan.FromSeconds(ScreenTimeService.IdleSeconds()));

    /// <summary>Windows closes Themia to replace it: everything typed is saved as on a quit, and the process ends by itself, before Windows ends it.</summary>
    private void OnClosingForUpdate()
    {
        if (_leavingForUpdate)
        {
            return;
        }

        _leavingForUpdate = true;
        Log.Info(Scope, "Windows closes Themia for an update; it saves and goes");
        RequestExit();
    }
}
