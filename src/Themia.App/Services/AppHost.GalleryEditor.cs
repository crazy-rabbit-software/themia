#if GALLERY_EDITOR
using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;

namespace Themia.App.Services;

/// <summary>[S-24000] The owner's start: straight into the widget gallery, being edited. Only in a build that has its editor.</summary>
internal sealed partial class AppHost
{
    /// <summary>Follows <c>--autostart</c>; a start that follows a frozen copy's never has it ([S-23863]).</summary>
    private const string EditGalleryFlag = "--edit-gallery";

    /// <summary>After the surfaces are built and have drawn; never where the widgets wait for Start.</summary>
    private void EditGalleryFromStart()
    {
        if (SafeMode || !Environment.GetCommandLineArgs().Contains(EditGalleryFlag, StringComparer.Ordinal))
        {
            return;
        }

        _dispatcher.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            if ((_windows.Find(w => w.Monitor.IsPrimary) ?? _windows.FirstOrDefault()) is not { } surface)
            {
                Log.Warn(Scope, "no display to edit the gallery on");
                return;
            }

            SetEditMode(true);
            surface.EditGalleryFromStart();
        });
    }
}
#endif
