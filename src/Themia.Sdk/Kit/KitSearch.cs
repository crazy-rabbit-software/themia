using Themia.Sdk.Bases.Head;

namespace Themia.Sdk.Kit;

/// <summary>
/// [S-18805] A kit list searched from its head ([S-18803], WR-108): the items whose title or subtitle holds every word typed
/// (a message's sender and subject, a row's headline and its line under it), in their order; an empty search keeps them all.
/// [S-20452] An item that says what is searched (<see cref="KitItem.Search"/>) is read by that alone.
/// </summary>
public static class KitSearch
{
    /// <summary>[S-18805] The <paramref name="items"/> <paramref name="query"/> finds.</summary>
    public static IReadOnlyList<KitItem> Found(IReadOnlyList<KitItem> items, string? query)
        => HeadSearch.Filter(items, query, item => item.Search is { } words ? [words] : [item.Title, item.Subtitle]);

    /// <summary>[S-18805] Whether a search hid every item there was: the list says nothing matches, not that it is empty.</summary>
    public static bool HidesAll(int all, int found, string? query) => all > 0 && found == 0 && !string.IsNullOrWhiteSpace(query);
}
