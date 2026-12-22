namespace Themia.Sdk.Items;

/// <summary>
/// [S-16651] [S-16652] [S-16950] Which items a list shows and in what order, whatever its kind (owner, 2026-11-23: "you should be
/// able to filter them out or rearrange to your liking"; "order and which items are shown should be combined"): every item
/// not hidden; the ones the user put in order first, as the order has them, every other after them in the order its kind
/// gives (a drive by letter, a Bluetooth device connected first). Ids compare ignoring case (a drive's root typed "e:\").
/// The same for an item's parts: the ones shown, in the user's order (a table's columns). Pure.
/// </summary>
public static class ItemOrder
{
    /// <summary>[S-16651] [S-16652] The items shown, in the user's order then their own.</summary>
    public static IReadOnlyList<T> Arrange<T>(IEnumerable<T> items, Func<T, string> id, IReadOnlyCollection<string> hidden, IReadOnlyList<string> order)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(hidden);
        return Ordered((items ?? []).Where(d => !hidden.Contains(id(d), StringComparer.OrdinalIgnoreCase)), id, order);
    }

    /// <summary>[S-16652] <paramref name="items"/> in the user's order: the ones it names as it names them, the rest as they came.</summary>
    public static IReadOnlyList<T> Ordered<T>(IEnumerable<T> items, Func<T, string> id, IReadOnlyList<string> order)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(order);
        int Place(T item)
        {
            var key = id(item);
            for (var i = 0; i < order.Count; i++)
            {
                if (string.Equals(order[i], key, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return int.MaxValue;
        }

        // OrderBy is stable: the rest keep the order their kind gave them.
        return [.. (items ?? []).OrderBy(Place)];
    }

    /// <summary>
    /// [S-16652] The order after the items shown were put in <paramref name="shown"/>'s order: those, then every id the old
    /// <paramref name="order"/> held that is not shown now (a stick not plugged in keeps its place for when it is back).
    /// </summary>
    public static List<string> Reordered(IReadOnlyList<string> order, IReadOnlyList<string> shown)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(shown);
        var next = shown.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        next.AddRange(order.Where(id => !next.Contains(id, StringComparer.OrdinalIgnoreCase)));
        return next;
    }

    /// <summary>
    /// [S-16950] The parts of <paramref name="offered"/> (the kind's, in its own order) in the user's <paramref name="order"/>: the
    /// ones it names first as it names them, the rest as the kind has them.
    /// </summary>
    public static IReadOnlyList<ItemPart> Parts(IReadOnlyList<ItemPart> offered, IReadOnlyList<ItemPart> order)
    {
        ArgumentNullException.ThrowIfNull(offered);
        ArgumentNullException.ThrowIfNull(order);
        var places = order.ToList();
        return [.. offered.OrderBy(p => places.IndexOf(p) is var at and >= 0 ? at : int.MaxValue)];
    }

    /// <summary>
    /// [S-20115] A move between two rows of the parts' checklist as a move between two parts, where some rows are a part's own
    /// details, which have no place: a row that is none is passed in the move's direction (Ctrl+Down over a detail reaches the
    /// next part), the last part or the first where none stands beyond it.
    /// </summary>
    /// <param name="parts">Each row in turn: whether it is a part's.</param>
    /// <returns>The two places among the parts; the same one twice where nothing moves.</returns>
    public static (int From, int To) PartMove(IReadOnlyList<bool> parts, int from, int to)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (from < 0 || from >= parts.Count || to < 0 || to >= parts.Count || !parts[from])
        {
            return (0, 0);
        }

        var step = to > from ? 1 : -1;
        while (to >= 0 && to < parts.Count && !parts[to])
        {
            to += step;
        }

        var places = parts.Count(p => p);
        int Place(int row) => Math.Clamp(parts.Take(Math.Max(0, row)).Count(p => p), 0, places - 1);
        return (Place(from), Place(to));
    }

    /// <summary>
    /// [S-16950] [S-16945] The parts shown, in the user's order: a table's columns. Never none: with every part left out, the title.
    /// </summary>
    public static IReadOnlyList<ItemPart> Shown(IReadOnlyList<ItemPart> offered, IItemParts config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var shown = Parts(offered, config.PartOrder).Where(p => !config.HiddenParts.Contains(p)).ToList();
        return shown.Count > 0 ? shown : [ItemPart.Title];
    }

    /// <summary>[S-16950] A part order once each, every one a part: a hand-edited list repaired, a note per one dropped (the hidden parts: <see cref="Themia.Sdk.Parts.PartRules.Repair{TPart, TTable}"/>).</summary>
    public static List<ItemPart> Repaired(List<ItemPart> parts, string kind, List<string> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        var kept = new List<ItemPart>();
        foreach (var part in parts ?? [])
        {
            if (Enum.IsDefined(part) && !kept.Contains(part))
            {
                kept.Add(part);
            }
            else
            {
                notes.Add($"{kind}: part '{part}' is unknown or there twice; dropped");
            }
        }

        return kept;
    }

    /// <summary>[S-16655] Ids once each, none empty: a hand-edited list repaired, a note per id dropped.</summary>
    public static List<string> Repaired(List<string> ids, string kind, string what, List<string> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        var kept = new List<string>((ids ?? []).Count);
        foreach (var id in ids ?? [])
        {
            if (!string.IsNullOrWhiteSpace(id) && !kept.Contains(id, StringComparer.OrdinalIgnoreCase))
            {
                kept.Add(id);
            }
            else
            {
                notes.Add($"{kind}: {what} '{id}' is empty or there twice; dropped");
            }
        }

        return kept;
    }

    /// <summary>[S-16951] An item list's shared keys repaired: its parts and their order; one note each.</summary>
    public static List<string> Repair(IItemList config, string kind)
    {
        ArgumentNullException.ThrowIfNull(config);
        var notes = new List<string>();
        notes.AddRange(Themia.Sdk.Parts.PartRules.Repair<ItemPart, ItemParts>(config, kind));
        config.PartOrder = Repaired(config.PartOrder, kind, notes);
        return notes;
    }
}
