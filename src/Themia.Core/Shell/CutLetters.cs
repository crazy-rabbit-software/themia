namespace Themia.Core.Shell;

/// <summary>
/// [S-20606] How much of a text cut with its ellipsis still stands, for the layout dump (<c>--layout-json</c>) the size
/// check reads: WinUI says that a text is trimmed, never where.
/// </summary>
public static class CutLetters
{
    /// <summary>
    /// The letters of <paramref name="text"/> that stand before the ellipsis in <paramref name="room"/>:
    /// the longest beginning that, with the ellipsis after it, <paramref name="width"/> measures no wider. A width grows with
    /// its letters, so the beginning is found by halving.
    /// </summary>
    public static int Kept(string text, Func<string, double> width, double room)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(width);
        var (least, most) = (0, text.Length);
        while (least < most)
        {
            var middle = (least + most + 1) / 2;
            if (width(text[..middle].TrimEnd() + "…") <= room)
            {
                least = middle;
            }
            else
            {
                most = middle - 1;
            }
        }

        return text[..least].TrimEnd().Length;
    }
}
