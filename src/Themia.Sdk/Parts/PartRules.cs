namespace Themia.Sdk.Parts;

/// <summary>
/// [S-19000]..[S-19006] [S-19010] The parts' rules, one set for every kind and for both sets a config holds (its parts, a
/// kind on the item base its details too: <see cref="IPartSet{TPart}"/>): what a new card leaves out, whether a part shows, turning one
/// on or off, the load's repair. Pure; the page's lines over them are <c>PartLines</c> (Themia.Sdk.WinUI).
/// </summary>
public static class PartRules
{
    /// <summary>Every part of <typeparamref name="TPart"/>, in the enum's order (the face's and the page's).</summary>
    public static IReadOnlyList<TPart> All<TPart>()
        where TPart : struct, Enum
        => Enum.GetValues<TPart>();

    /// <summary>[S-19000] What a new card leaves out: the parts its table starts hidden.</summary>
    public static List<TPart> Initial<TPart, TTable>()
        where TPart : struct, Enum
        where TTable : IPartTable<TPart>
        => [.. All<TPart>().Where(TTable.StartsHidden)];

    /// <summary>[S-19002] Whether <paramref name="part"/> is drawn: offered by the look and not left out.</summary>
    public static bool Shows<TPart>(IPartSet<TPart> config, TPart part)
        where TPart : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Offers(part) && !config.LeftOut.Contains(part);
    }

    /// <summary>[S-19002] The parts drawn, in the enum's order.</summary>
    public static IReadOnlyList<TPart> Shown<TPart>(IPartSet<TPart> config)
        where TPart : struct, Enum
        => [.. All<TPart>().Where(p => Shows(config, p))];

    /// <summary>
    /// [S-19004] <paramref name="part"/> turned on or off, the list kept in the enum's order. Where the face is its parts
    /// (<see cref="IPartTable{TPart}.KeepsOne"/>) the last offered part shown stays: the change is refused.
    /// </summary>
    /// <returns>Whether anything changed.</returns>
    public static bool Set<TPart, TTable>(IPartSet<TPart> config, TPart part, bool on)
        where TPart : struct, Enum
        where TTable : IPartTable<TPart>
    {
        ArgumentNullException.ThrowIfNull(config);
        var hidden = config.LeftOut.Contains(part);
        if (hidden != on)
        {
            return false;
        }

        if (!on && TTable.KeepsOne && !All<TPart>().Any(p => !p.Equals(part) && Shows(config, p)))
        {
            return false;
        }

        var next = new HashSet<TPart>(config.LeftOut);
        if (on)
        {
            next.Remove(part);
        }
        else
        {
            next.Add(part);
        }

        config.LeftOut = [.. All<TPart>().Where(next.Contains)];
        return true;
    }

    /// <summary>
    /// [S-19006] The stored list repaired: an unknown or repeated part dropped (one note for them), the rest in the enum's order;
    /// where the face is its parts and none it offers is shown, every part again (a note).
    /// </summary>
    public static IReadOnlyList<string> Repair<TPart, TTable>(IPartSet<TPart> config, string kind)
        where TPart : struct, Enum
        where TTable : IPartTable<TPart>
    {
        ArgumentNullException.ThrowIfNull(config);
        var notes = new List<string>();
        var stored = config.LeftOut ?? [];
        var known = new HashSet<TPart>();
        var dropped = stored.Count(part => !Enum.IsDefined(part) || !known.Add(part));
        if (dropped > 0)
        {
            notes.Add($"{kind}: {dropped} unknown or repeated hidden part(s) dropped");
        }

        config.LeftOut = [.. All<TPart>().Where(known.Contains)];
        if (TTable.KeepsOne && config.LeftOut.Count > 0 && !All<TPart>().Any(p => Shows(config, p)))
        {
            config.LeftOut = [];
            notes.Add($"{kind} showed no part; it shows every one again");
        }

        return notes;
    }
}
