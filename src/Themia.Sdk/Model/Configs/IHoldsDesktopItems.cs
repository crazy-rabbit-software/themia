using Themia.Sdk;
using Themia.Sdk.Items;

namespace Themia.Core.Model;

/// <summary>
/// [S-13000] The config of a widget that holds desktop icons in a box of its own: a <b>fence</b>. The host's
/// desktop rules (<c>DesktopFences</c>, the reconcile, the undo snapshot) read and rewrite these without knowing the
/// module that draws it, as they do <see cref="IDesktopItemConfig"/>.
/// <para>
/// [S-13040] An item a fence holds is a desktop icon of the same view (one item widget, [S-13015]) that the fence lays on
/// a cell of the fence's own size ([S-19950]) in its body; the keys are the desktop's (<see cref="DesktopItemKeys"/>), in the fence's
/// order, each once. It is never a free icon of that view besides ([S-13001]).
/// [S-21750] An own icon is held the same way, by its own key (<see cref="DesktopItemKeys.Own"/>); it is on no list of the
/// shell's, so only its icon's going takes it out.
/// </para>
/// </summary>
public interface IHoldsDesktopItems : IHeaded
{
    /// <summary>The icons' keys (<see cref="DesktopItemKeys.Of"/>), in the order the fence lays them in its cells.</summary>
    List<string> Items { get; set; }

    /// <summary>[S-13004] Which new desktop items arrive here instead of on the free desktop.</summary>
    FenceRuleSet Rules { get; }

    /// <summary>[S-13043] The first row of its items its body shows (whole rows: its cells stay on the grid), [S-19958] in a Horizontal list the first item; 0 for the start.</summary>
    int Scroll { get; set; }

    /// <summary>[S-13013] Its standing sort: the order it shows its items in; null for the order they were put in (a drop's place kept).</summary>
    Themia.Core.Desktop.DesktopSortBy? Sort { get; set; }

    /// <summary>[S-10910] Its title.</summary>
    string Name { get; set; }

    /// <summary>[S-25128] Its title as it is read: its name, or what its kind is called.</summary>
    string Title => Name;

    /// <summary>[S-25128] What its rules take, in the words of its title bar; empty for a fence that holds what is put in it or that has no rule.</summary>
    string Takes => string.Empty;

    /// <summary>[S-13022] What it shows: what was put in, every desktop item its rules match, or files a search finds.</summary>
    FenceSource Source { get; set; }

    /// <summary>[S-19950] How its items are drawn, the name under the icon, beside it or on hover alone: its own, never the desktop's.</summary>
    DesktopIconLayout IconLayout { get; set; }

    /// <summary>[S-19950] The size its items are drawn at: its own, never the desktop's.</summary>
    DesktopIconSize IconSize { get; set; }

    /// <summary>[S-19957] The kind of list its items stand in: List, RowList (the Horizontal list) or Grid; any other is drawn as a Grid.</summary>
    ItemStyle Style { get; set; }

    /// <summary>[S-19957] A List's density: its rows' height and their icons' size.</summary>
    ItemDensity Density { get; set; }

    /// <summary>[S-13023] A search fence's place, recency and count (its rules are <see cref="Rules"/>).</summary>
    FenceQuery Query { get; set; }

    /// <summary>[S-25050] What tells it from the other tabs of its frame; null for the one the frame began with, and for a fence that never had another.</summary>
    string? TabId { get; set; }

    /// <summary>[S-25050] The other tabs of the frame, in their order, while this one is shown: each a fence of its own with its items, rules and sorting. Empty for a fence without tabs and for a tab that is not shown.</summary>
    IReadOnlyList<IHoldsDesktopItems> Tabs { get; }

    /// <summary>[S-25050] Where among <see cref="Tabs"/> this one stands.</summary>
    int TabAt { get; }

    /// <summary>[S-25054] The colour its tab is marked with (#RRGGBB); null for none.</summary>
    string? TabColour { get; set; }

    /// <summary>[S-25050] Carry <paramref name="others"/> as the frame's other tabs, this one at <paramref name="at"/> among them. The host's rules alone (<c>DesktopFences.Frame</c>).</summary>
    void SetTabs(IReadOnlyList<IHoldsDesktopItems> others, int at);
}
