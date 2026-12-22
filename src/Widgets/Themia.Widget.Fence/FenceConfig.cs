using Themia.Core.Desktop;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-10900] [S-13000] What one fence remembers: its title, the desktop items it holds (by their keys, in its order:
/// <see cref="IHoldsDesktopItems"/>, which the host's desktop rules read and rewrite), whether it is rolled up (its box
/// stays the open one in every layout, [S-19610]), its standing sort, its rules for new items, how its title bar rolls it up, and its own item style and size ([S-19950]). Every property is
/// stored; <see cref="Clone"/> copies each.
/// </summary>
public sealed class FenceConfig : WidgetConfig, IHoldsDesktopItems
{
    /// <summary>The longest title kept.</summary>
    public const int MaxName = Themia.Sdk.Bases.Head.HeadLayout.MaxTitle;

    /// <inheritdoc />
    public string Name { get; set; } = string.Empty;

    /// <inheritdoc />
    public List<string> Items { get; set; } = [];

    /// <inheritdoc />
    public FenceRuleSet Rules { get; set; } = new();

    /// <inheritdoc />
    public bool RolledUp { get; set; }

    /// <inheritdoc />
    public int Scroll { get; set; }

    /// <inheritdoc />
    public DesktopSortBy? Sort { get; set; }

    /// <summary>[S-10912] A click on the title bar rolls the fence up (and unrolls it), as Fences' own; on by default.</summary>
    public bool RollUpOnClick { get; set; } = true;

    /// <summary>[S-10913] A rolled-up fence opens while the pointer rests on its title bar, and rolls up again when it leaves.</summary>
    public bool HoverPeek { get; set; } = true;

    /// <inheritdoc />
    public FenceSource Source { get; set; } = FenceSource.Held;

    /// <inheritdoc />
    public FenceQuery Query { get; set; } = new();

    /// <summary>[S-19950] How its items are drawn: the fence's own choice (owner, 2026-12-22, WR-123), never the desktop's; a new fence's the name under the icon.</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-19950] The size its items are drawn at: the fence's own choice, never the desktop's; a new fence's Medium.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    public override WidgetConfig Clone() => new FenceConfig
    {
        Name = Name,
        Items = [.. Items],
        Rules = Rules.Clone(),
        RolledUp = RolledUp,
        Scroll = Scroll,
        Sort = Sort,
        RollUpOnClick = RollUpOnClick,
        HoverPeek = HoverPeek,
        Source = Source,
        Query = Query.Clone(),
        IconLayout = IconLayout,
        IconSize = IconSize,
    };

    /// <summary>
    /// [S-13002] A hand-edited file made whole: a null list or rule set is empty, the title loses its control characters and
    /// is cut at <see cref="MaxName"/>. The items' keys and the rest are the host's load rules (<c>DesktopFences.Repair</c>).
    /// </summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        if (Items is null)
        {
            Items = [];
            repairs.Add("a fence's items were null; it holds none");
        }

        if (Rules is null)
        {
            Rules = new FenceRuleSet();
            repairs.Add("a fence's rules were null; it has none");
        }

        if (Query is null)
        {
            Query = new FenceQuery();
            repairs.Add("a fence's query was null; it has the default one");
        }

        if (!Enum.IsDefined(Source))
        {
            Source = FenceSource.Held;
            repairs.Add("a fence had an unknown source; it holds what is put in");
        }

        // [S-19950] A number that names no item style or size: a new fence's.
        if (!Enum.IsDefined(IconLayout))
        {
            repairs.Add($"a fence's item style {(int)IconLayout} is not an item style; its names stand under the icons");
            IconLayout = DesktopIconLayout.Below;
        }

        if (!Enum.IsDefined(IconSize))
        {
            repairs.Add($"a fence's item size {(int)IconSize} is not an item size; its items are Medium");
            IconSize = DesktopIconSize.Medium;
        }

        repairs.AddRange(FenceSearch.Repair(Query));

        var name = CleanName(Name);
        if (!string.Equals(name, Name, StringComparison.Ordinal))
        {
            Name = name;
            repairs.Add("a fence's title was trimmed");
        }

        return repairs;
    }

    /// <summary>[S-10910] [S-18802] A title as it is kept: the head's rule (no control character, trimmed, at most <see cref="MaxName"/> characters).</summary>
    public static string CleanName(string? typed) => Themia.Sdk.Bases.Head.HeadLayout.CleanTitle(typed, string.Empty);
}
