using Themia.App.Widgets;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>[S-25051] [S-25054] [S-25055] The tabs of a title bar in edit mode, where the card has the pointer: a click shows one, a drag takes it out or to another place.</summary>
internal sealed partial class WidgetCard
{
    /// <summary>The tab the held press went down on.</summary>
    private WidgetTab? _heldTab;

    /// <summary>The tab at <paramref name="at"/> (the surface's DIPs), or null.</summary>
    private WidgetTab? TabAt(Point at)
        => _running && _view is IWidgetTabs tabs ? tabs.TabAt(ParentSurface().TransformToVisual(_view).TransformPoint(at)) : null;

    /// <summary>The held press ended on a tab: where it was dragged it lands, a click on another than the shown one shows it. False where the click is the card's own.</summary>
    private bool EndTabPress(WidgetTab tab)
    {
        if (_moved)
        {
            _host.EndTab(drop: true);
            return true;
        }

        if (tab.Shown)
        {
            return false;
        }

        _host.ShowTab(tab.Id);
        return true;
    }

    /// <summary>[S-20221] Escape while a tab is held: it stays where it was. False while none is.</summary>
    internal bool GiveUpTab()
    {
        if (_heldTab is null || !_dragging)
        {
            return false;
        }

        // First: letting the pointer go is heard as the press's end, which lands it.
        (_dragging, _narrowOnRelease, _heldTab) = (false, false, null);
        _host.EndTab(drop: false);
        ReleasePointerCaptures();
        _host.PressEnded(this);
        return true;
    }
}
