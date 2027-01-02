using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-15666] One layout's fences looked up once: its fences in the layout's order, each desktop icon by its key (the
/// first, the one a view keeps, [S-13015]; [S-21750] an own icon by its own), and the icons the fences hold by widget id with their fence and place
/// (<see cref="Members"/>). Built from the layout as it is (<see cref="Of"/>) and read as long as it is unchanged: the
/// host keeps one per layout between two changes of the state, so a drag step's questions (<see cref="FenceAt"/>), the
/// surface's paint order and what the fences hide are answered without walking the layout again. A rule that changes the
/// layout builds its own.
/// </summary>
public sealed class FenceIndex
{
    private readonly Dictionary<string, WidgetInstance> _icons;
    private readonly Dictionary<string, (FenceOn Fence, int Index)> _members;
    private readonly Dictionary<string, FenceOn> _fencesById;
    private readonly Dictionary<string, FenceOn> _holding;

    private FenceIndex(Arrangement layout, List<FenceOn> fences, Dictionary<string, WidgetInstance> icons, Dictionary<string, (FenceOn, int)> members, Dictionary<string, FenceOn> byId, Dictionary<string, FenceOn> holding)
    {
        Layout = layout;
        Fences = fences;
        _icons = icons;
        _members = members;
        _fencesById = byId;
        _holding = holding;
    }

    /// <summary>The layout it was built from.</summary>
    public Arrangement Layout { get; }

    /// <summary>The view's fences, in its widgets' order; [S-25050] of a frame every tab, in their order.</summary>
    public IReadOnlyList<FenceOn> Fences { get; }

    /// <summary>Whether the view has a fence.</summary>
    public bool HasFences => Fences.Count > 0;

    /// <summary>[S-13042] The icons the fences hold, by widget id: the fence and the item's place in its order.</summary>
    public IReadOnlyDictionary<string, (FenceOn Fence, int Index)> Members => _members;

    /// <summary>The layout's fences and their icons, read now.</summary>
    public static FenceIndex Of(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var fences = new List<FenceOn>();
        var icons = new Dictionary<string, WidgetInstance>(DesktopItemKeys.Comparer);
        var byId = new Dictionary<string, FenceOn>(StringComparer.Ordinal);
        foreach (var widget in layout.Widgets)
        {
            if (widget.Config is IHoldsDesktopItems fence)
            {
                foreach (var tab in FenceTabs.Of(fence))
                {
                    var on = new FenceOn(widget, tab);
                    fences.Add(on);
                    byId.TryAdd(on.Id, on);
                    byId.TryAdd(on.Key, on);
                }
            }

            if (widget.Config is IDesktopItemConfig icon)
            {
                icons.TryAdd(DesktopItemKeys.Of(icon), widget);
            }
        }

        var members = new Dictionary<string, (FenceOn, int)>(StringComparer.Ordinal);
        var holding = new Dictionary<string, FenceOn>(DesktopItemKeys.Comparer);
        foreach (var on in fences)
        {
            for (var i = 0; i < on.Fence.Items.Count; i++)
            {
                var key = on.Fence.Items[i];
                holding.TryAdd(key, on);
                if (icons.TryGetValue(key, out var held))
                {
                    members.TryAdd(held.Id, (on, i));
                }
            }
        }

        return new FenceIndex(layout, fences, icons, members, byId, holding);
    }

    /// <summary>[S-25050] The fence or tab asked for by <paramref name="id"/> (<see cref="FenceOn.Id"/>), or null.</summary>
    public FenceOn? Tab(string id) => _fencesById.TryGetValue(id, out var fence) ? fence : null;

    /// <summary>[S-13015] The icon <paramref name="key"/> names on the view (a desktop item's, an own icon), or null.</summary>
    public WidgetInstance? Icon(string key) => _icons.TryGetValue(key, out var icon) ? icon : null;

    /// <summary>[S-13001] The fence of the view that holds <paramref name="key"/> (the first in the view's order), or null.</summary>
    public FenceOn? Holding(string key) => _holding.TryGetValue(key, out var fence) ? fence : null;

    /// <summary>
    /// [S-13041] [S-13047] The fence the widget <paramref name="widgetId"/> stands for to the desktop's own icons: that fence
    /// itself, or the fence that holds that icon; null for any other widget.
    /// </summary>
    public FenceOn? FenceAt(string widgetId)
        => _fencesById.TryGetValue(widgetId, out var fence) ? fence
            : _members.TryGetValue(widgetId, out var member) ? member.Fence : null;

    /// <summary>[S-13042] The free desktop icons of the view (an own icon too): every item widget no fence holds.</summary>
    public List<WidgetInstance> FreeIcons()
        => [.. Layout.Widgets.Where(w => w.Config is IDesktopItemConfig && !_members.ContainsKey(w.Id))];
}
