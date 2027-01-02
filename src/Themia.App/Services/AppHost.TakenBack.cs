using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// [S-25127] An icon a fence would take straight back can't be let go on the free desktop, and why, in words (the owner,
/// 2027-01-02: "i can still move the items out of the fence and then they just get put back, but this is just confusing. dont let
/// the user even move it out"). Core says which (<see cref="DesktopFences.TakesBack"/>).
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>[S-25127] [S-25128] Why the items <paramref name="keys"/> can't be free on <paramref name="layout"/>; null where they can.</summary>
    internal string? TakenBack(Arrangement layout, IEnumerable<string> keys)
    {
        var fences = FencesOf(layout);
        if (DesktopFences.TakesBack(fences, DesktopFences.Elsewhere(State, layout.View), keys, HostDesktopItems.Instance.Find) is not { } back)
        {
            return null;
        }

        var (on, what) = (back.Fence, back.Fence.Fence.Takes);
        return on.Fence.Items.Contains(back.Item.Key, DesktopItemKeys.Comparer)
            ? Str.Desktop_Fence_CollectsThis.Format(("what", what))
            : Str.Desktop_Fence_Collects.Format(("name", on.Fence.Title), ("what", what));
    }

    /// <summary>[S-25130] A move held over another display can't be let go there: a fence of that display's view takes an icon of it back.</summary>
    internal bool HandOffRefused { get; private set; }

    /// <summary>[S-25130] Why <paramref name="payload"/> can't be let go at <paramref name="at"/> (the root's DIPs) of another display; null where it can. A fence under the pointer takes the icons, and a fence on the move keeps its own.</summary>
    private string? HandOffTakenBack(DesktopWindow target, Windows.Foundation.Point at, PlacementPayload payload)
    {
        var carried = payload.Widgets.Select(w => w.Config).OfType<IHoldsDesktopItems>().SelectMany(DesktopFences.AllOf).ToHashSet(DesktopItemKeys.Comparer);
        List<string> keys = [.. payload.Widgets.Select(w => w.Config).OfType<IDesktopItemConfig>().Select(DesktopItemKeys.Of).Where(key => !carried.Contains(key))];
        return keys.Count == 0 || target.FenceUnder(at) is not null ? null : TakenBack(target.Layout, keys);
    }

    /// <summary>[S-25130] Why the widgets of <paramref name="landed"/> can't land where the keys moved them on <paramref name="surface"/>; null where they can.</summary>
    internal string? NudgeRefused(DesktopWindow surface, IReadOnlyDictionary<string, FracRect> landed) => FencePreview(surface, landed, null, null)?.Refused;

    /// <summary>[S-25130] The running drag of the desktop's icons can't be let go on the empty desktop of <paramref name="target"/>: why; null where it can.</summary>
    internal string? DeskDragTakenBack(DesktopWindow target) => _deskDrag is { } drag ? TakenBack(target.Layout, drag.Keys) : null;

    /// <summary>[S-25130] The desktop's own files among <paramref name="drag"/>, from a window of Explorer, can't be let go on the empty desktop of <paramref name="target"/>: why; null where they can.</summary>
    internal string? DeskFilesTakenBack(DesktopWindow target, WidgetDrag drag) => TakenBack(target.Layout, Listed(drag.Desk.Here));

    /// <summary>[S-25130] Something other than a drag was to put icons where a fence takes them back: said once, in the words the drag says.</summary>
    internal void SayTakenBack(string words) => Notices.Show(new Notice(NoticeKind.Info, words));
}
