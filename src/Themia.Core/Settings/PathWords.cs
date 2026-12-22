namespace Themia.Core.Settings;

/// <summary>
/// [S-20502] A path or an address too long for its box, by its end: the file's or the folder's name is what tells one from
/// another. Whole folders go from its start, an ellipsis in their place; a name too long by itself loses its own start, never
/// its extension.
/// </summary>
public static class PathWords
{
    private const string Cut = "\u2026";

    /// <summary>As much of the end of <paramref name="path"/> as <paramref name="fits"/>: all of it where it does.</summary>
    public static string End(string path, Func<string, bool> fits)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(fits);
        if (fits(path))
        {
            return path;
        }

        var name = 0;
        for (var at = 1; at < path.Length - 1; at++)
        {
            if (path[at] is not ('\\' or '/'))
            {
                continue;
            }

            name = at + 1;
            if (fits(Cut + path[at..]))
            {
                return Cut + path[at..];
            }
        }

        for (var at = name + 1; at < path.Length; at++)
        {
            if (!char.IsLowSurrogate(path[at]) && fits(Cut + path[at..]))
            {
                return Cut + path[at..];
            }
        }

        return Cut;
    }
}
