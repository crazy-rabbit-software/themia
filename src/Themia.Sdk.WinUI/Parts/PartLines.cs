using Themia.Core.Settings;
using Themia.Sdk.Parts;

namespace Themia.Sdk.WinUI.Parts;

/// <summary>
/// [S-19003] A kind's parts on its page, the one structure every widget has (WR-81, owner 2026-12-12: "i would like the
/// settings to actually always have the same structure, for all the configuration options"): under the looks (the Style
/// tab's lines, <see cref="WidgetMenuLines.StyleLines"/>) one card per group that
/// has a part the look offers, in <see cref="PartGroup"/>'s order, titled with the group's shared words and glyph, each part a
/// switch named by the kind's table; a group of one part is its switch alone, under the group's glyph. No widget builds a part's switch by hand; the item lists keep their reorderable
/// checklist (<c>ItemMenuLines.Parts</c>) over the same contract and rules, and their kind's own details
/// (<see cref="IHasDetails{TDetail}"/>, [S-19010]) are these cards, one call more.
/// </summary>
public static class PartLines
{
    public static void Add<TPart, TTable>(WidgetMenuLines menu, IPartSet<TPart> config)
        where TPart : struct, Enum
        where TTable : IPartTable<TPart>
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        foreach (var group in PartGroups.All)
        {
            var parts = PartRules.All<TPart>().Where(part => TTable.Group(part) == group && config.Offers(part)).ToList();
            var lines = parts
                .Select(part => (SettingsLine)menu.Toggle(parts.Count == 1 ? PartGroups.Glyph(group) : null, TTable.Name(part), PartRules.Shows(config, part),
                    on => PartRules.Set<TPart, TTable>(config, part, on)))
                .ToList();
            if (lines.Count == 1)
            {
                // A card round one switch is a click for nothing: the switch stands on the level itself.
                menu.StyleLines.Add(lines[0]);
            }
            else if (lines.Count > 0)
            {
                menu.StyleLines.Add(WidgetMenuLines.Submenu(PartGroups.Glyph(group), PartGroups.Name(group), lines));
            }
        }
    }
}
