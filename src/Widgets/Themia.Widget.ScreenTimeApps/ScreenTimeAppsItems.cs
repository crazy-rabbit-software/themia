using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>[S-22667] The apps as items of the shared list, busiest first: icon, name, time. Pure.</summary>
public static class ScreenTimeAppsItems
{
    /// <summary>What an item is made of.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: false, End: true, Bar: false, Note: false, Reading: true) { Flow = ItemFlow.One };

    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.End];

    public static IReadOnlyList<Item> Of(ScreenTimeAppsFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return [.. facts.Apps.Select(app => new Item(
            app.Key,
            app.Name,
            new ItemLead(Glyphs.Program, Key: app.Path),
            End: ItemEnd.Length(Strings.Current, TimeSpan.FromSeconds(app.Seconds)) with { Hold = facts.Longest },
            Tooltip: app.Tip))];
    }
}
