using Microsoft.UI.Xaml;
using Themia.Core.Diagnostics;

namespace Themia.App.Shell;

/// <summary>[S-23862] This surface's part of <see cref="LayoutRescue"/>.</summary>
internal sealed partial class DesktopWindow
{
    /// <summary>What it could not put right was said once; a surface that lays again may be put right again.</summary>
    private bool _rescueGivenUp;

    private bool _rescuing;

    /// <summary>Take what throws in this surface's layout off it, if anything does.</summary>
    internal void RescueLayout()
    {
        if (_closed || _rescuing || !_root.IsLoaded)
        {
            return;
        }

        _rescuing = true;
        try
        {
            Rescue();
        }
        finally
        {
            _rescuing = false;
        }
    }

    /// <summary>[S-23952] A layout without end reached the frame: say what was open here and which parts went round. Never throws.</summary>
    internal void SayRestless()
    {
        if (_closed || !_root.IsLoaded)
        {
            return;
        }

        try
        {
            Log.Warn(Scope, $"a layout without end; {Standing()}: {RestlessParts.Of(_root)}");
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "the parts of a layout without end could not be named", ex);
        }
    }

    /// <summary>The display and what is open on it, for the log.</summary>
    private string Standing()
        => $"{_monitor.GdiName}, {_root.ActualWidth:0}x{_root.ActualHeight:0} at {RasterScale:P0}{(EditMode ? ", edit mode" : string.Empty)}{GallerySaid()}{(_flyout is null ? string.Empty : _open.IsSelection ? ", the selection's page open" : $", the page {_open.PageId} open")}";

    private void Rescue()
    {
        if (LayoutRescue.Lay(_root) is not { } error)
        {
            _rescueGivenUp = false;
            return;
        }

        if (_rescueGivenUp)
        {
            return;
        }

        Log.Warn(Scope, $"the layout on {Standing()} throws at every pass (0x{error.HResult:X8}); looking for the part that does", error);

        var broken = LayoutRescue.Broken(_root);
        foreach (var (card, thrown) in broken ?? [])
        {
            card.StopForLayout(thrown);
            card.Visibility = Visibility.Visible;
        }

        if (LayoutRescue.Lay(_root) is null)
        {
            Log.Info(Scope, $"the layout on {_monitor.GdiName} is right again: {broken?.Count ?? 0} widgets stopped");
            return;
        }

        if (_widgetGallery is { } gallery)
        {
            Log.Error(Scope, $"it is the gallery itself{GallerySaid()}: closed");
            _galleryDragging = _galleryIcons = false;
            CloseWidgetGallery();
            DropRestingGalleries();
            if (gallery.Parent is not null)
            {
                gallery.Visibility = Visibility.Collapsed;
            }
        }

        if (LayoutRescue.Lay(_root) is { } left)
        {
            _rescueGivenUp = true;
            Log.Error(Scope, $"the layout on {_monitor.GdiName} still throws; it is no widget and no gallery", left);
        }
    }

    /// <summary>Where the open gallery stands, for the log: never what is searched for.</summary>
    private string GallerySaid() => _widgetGallery is not { } gallery ? string.Empty
        : gallery.ForIcons ? $", the icon gallery open on {(gallery.TakesIcons ? NotOnViewTab : ThisPcTab)}"
        : $", the widget gallery open on {(gallery.Searching ? "a search" : gallery.Category.Id)}, {WidgetGalleryView.Ground}, scrolled {gallery.Scrolled}";
}
