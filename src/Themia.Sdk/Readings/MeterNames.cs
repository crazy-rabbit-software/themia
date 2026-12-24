namespace Themia.Sdk.Readings;

/// <summary>
/// [S-20959] The name a card says in a room: the longest wording that is whole. A name that ends in its own short one ("photographs (P:)" with
/// "P:") is cut before that end where it is too long ("photogr… (P:)"), and the short one stands alone only where not three of its letters fit.
/// </summary>
public static class MeterNames
{
    private const int Least = 3;

    /// <param name="names">The wordings, longest first.</param>
    /// <param name="wide">What a text takes.</param>
    /// <returns>Null: not even the shortest is whole.</returns>
    public static string? Fit(IReadOnlyList<string> names, double room, Func<string, double> wide)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(wide);
        return names.Count == 0 ? null
            : wide(names[0]) <= room ? names[0]
            : Cut(names, room, wide) ?? names.Skip(1).FirstOrDefault(n => wide(n) <= room);
    }

    /// <summary>The first name cut to the room, its end kept; null: it is none that is cut, or three letters have no room.</summary>
    public static string? Cut(IReadOnlyList<string> names, double room, Func<string, double> wide)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(wide);
        if (names.Count < 2 || End(names) is not { } end)
        {
            return null;
        }

        var name = names[0][..^end.Length];
        string At(int letters) => name[..(char.IsHighSurrogate(name[letters - 1]) ? letters - 1 : letters)].TrimEnd(' ', '(', '\\') + "…" + end;
        var (least, most) = (Least, name.Length - 1);
        if (most < least || wide(At(least)) > room)
        {
            return null;
        }

        while (least < most)
        {
            var middle = (least + most + 1) / 2;
            (least, most) = wide(At(middle)) <= room ? (middle, most) : (least, middle - 1);
        }

        return At(least);
    }

    /// <summary>" (P:)" of "photographs (P:)" with "P:"; null: the name does not end in its short one.</summary>
    private static string? End(IReadOnlyList<string> names)
        => $" ({names[^1]})" is var end && names[0].Length > end.Length && names[0].EndsWith(end, StringComparison.Ordinal) ? end : null;
}
