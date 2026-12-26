namespace Themia.Core.Files;

/// <summary>What the desktop does with the files of a drop.</summary>
public enum DesktopDropWay
{
    /// <summary>The desktop folder's own shell target does it, as on Windows' desktop: a copy, a move or shortcuts.</summary>
    Windows,

    /// <summary>[S-24490] What is on the desktop already is placed where it was dropped, and no file of it is touched.</summary>
    Place,

    /// <summary>[S-24494] The right button let go: Themia's own menu asks, whose Move here places.</summary>
    Ask,
}

/// <summary>
/// [S-24490]..[S-24494] Files dropped or pasted onto the desktop, told apart: those that lie in a desktop folder already
/// (<see cref="Here"/>), which are only placed as icons, and all others (<see cref="Others"/>), which Windows brings. Owner,
/// 2026-12-26: "it currently shows as same destination, themia should recognize that and should not try to move it onto the
/// desktop but if it is not already on the desktop place it as item there in that view". Pure: the disk is asked through
/// what <see cref="Of"/> is handed.
/// </summary>
/// <param name="Here">The desktop items among them by their keys: the desktop folder as Windows names it, and the file's long name.</param>
/// <param name="Others">The paths of all others, as the drag names them.</param>
public sealed record DesktopDrop(IReadOnlyList<string> Here, IReadOnlyList<string> Others)
{
    /// <summary>
    /// [S-24491] <paramref name="paths"/> told apart by the desktop's <paramref name="folders"/> (the user's, wherever it is
    /// redirected, and the public one). Only what lies directly in one is on the desktop; a subfolder's file is not.
    /// </summary>
    /// <param name="real">A folder's one true path, short names and links resolved; null where it cannot be told, and the
    /// folder then goes by the name it was given.</param>
    /// <param name="longName">A path with its last part's long name (<c>NOTES~1.TXT</c> is <c>Notes for Anna.txt</c>).</param>
    public static DesktopDrop Of(IReadOnlyList<string> paths, IReadOnlyList<string> folders, Func<string, string?> real, Func<string, string> longName)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(real);
        ArgumentNullException.ThrowIfNull(longName);

        // Each folder asked once, and only where its name alone does not say it.
        var known = new Dictionary<string, string>(StringComparer.Ordinal);
        string Real(string folder)
        {
            var name = FileDrops.Normalize(folder);
            if (!known.TryGetValue(name, out var at))
            {
                known[name] = at = real(folder) is { Length: > 0 } found ? FileDrops.Normalize(found) : name;
            }

            return at;
        }

        var desktops = folders.Where(f => !string.IsNullOrWhiteSpace(f)).ToList();
        var here = new List<string>();
        var others = new List<string>();
        foreach (var path in paths)
        {
            var parent = Path.IsPathFullyQualified(path) ? Path.GetDirectoryName(path.Replace('/', '\\').TrimEnd('\\')) : null;
            var desktop = parent is null ? null
                : desktops.Find(f => FileDrops.SamePath(f, parent)) ?? desktops.Find(f => string.Equals(Real(f), Real(parent), StringComparison.Ordinal));
            if (desktop is null)
            {
                others.Add(path);
                continue;
            }

            var key = Path.Combine(desktop, Path.GetFileName(longName(path).Replace('/', '\\').TrimEnd('\\')));
            if (!here.Contains(key, StringComparer.OrdinalIgnoreCase))
            {
                here.Add(key);
            }
        }

        return new DesktopDrop(here, others);
    }

    /// <summary>
    /// [S-24490] [S-24493] What a drop with <paramref name="keys"/> held does. With nothing of the desktop in it, Windows' own. Ctrl
    /// (a copy, "- Copy") and Alt or Ctrl+Shift (shortcuts) are real file work, Windows' too, where the source allows them; a
    /// plain drop and Shift place.
    /// </summary>
    /// <param name="rightButton">Whether the right button drags: it asks when it is let go.</param>
    public DesktopDropWay Way(uint keys, bool rightButton, DropEffect allowed)
    {
        if (Here.Count == 0)
        {
            return DesktopDropWay.Windows;
        }

        if (rightButton)
        {
            return DesktopDropWay.Ask;
        }

        var (ctrl, shift, alt) = ((keys & SurfaceDrops.KeyControl) != 0, (keys & SurfaceDrops.KeyShift) != 0, (keys & SurfaceDrops.KeyAlt) != 0);
        var asked = alt || (ctrl && shift) ? DropEffect.Link : ctrl ? DropEffect.Copy : DropEffect.None;
        return asked != DropEffect.None && allowed.HasFlag(asked) ? DesktopDropWay.Windows : DesktopDropWay.Place;
    }

    /// <summary>
    /// [S-24492] What the source is told once a drop placed icons: never a move, whatever Windows did with the other files
    /// (<paramref name="others"/>). A source told "moved" may delete what it dragged, and what was placed is still where it was.
    /// </summary>
    public static DropEffect Answer(DropEffect others) => others & ~DropEffect.Move;
}
