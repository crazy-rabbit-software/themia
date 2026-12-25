namespace Themia.Sdk;

/// <summary>
/// [S-5512] Which of the system image list's overlays a desktop item's icon is drawn with, as a pure rule: the
/// host asks the shell for the item's overlay (<c>SHGFI_OVERLAYINDEX</c>, one-based, 0 for none) and composes
/// the one this gives through the image list (<c>INDEXTOOVERLAYMASK</c>). The shortcut arrow is never drawn
/// (owner, 2026-12-17, WR-104: "dont show the shortcut icon on the bottom left in any of the views"); every
/// other overlay the shell gives (a share, a sync engine's state) is.
/// </summary>
public static class DesktopIconOverlay
{
    /// <summary>
    /// [S-23741] A thumbnail (premultiplied BGRA, <paramref name="width"/> x <paramref name="height"/>) centred on the square it is
    /// drawn in, with the item's overlay (a square of <paramref name="side"/>, a sync engine's mark in its corner) over it, as
    /// Explorer marks a thumbnail. The square's side is the thumbnail's longer one.
    /// </summary>
    public static byte[] OnThumbnail(byte[] picture, int width, int height, byte[] overlay, int side)
    {
        ArgumentNullException.ThrowIfNull(picture);
        ArgumentNullException.ThrowIfNull(overlay);
        ArgumentOutOfRangeException.ThrowIfNotEqual(picture.Length, width * height * 4);
        ArgumentOutOfRangeException.ThrowIfNotEqual(overlay.Length, side * side * 4);
        var square = Math.Max(width, height);
        var (left, top) = ((square - width) / 2, (square - height) / 2);
        var result = new byte[square * square * 4];
        for (var y = 0; y < height; y++)
        {
            Buffer.BlockCopy(picture, y * width * 4, result, (((top + y) * square) + left) * 4, width * 4);
        }

        for (var y = 0; y < square; y++)
        {
            for (var x = 0; x < square; x++)
            {
                var from = (((y * side / square) * side) + (x * side / square)) * 4;
                var to = ((y * square) + x) * 4;
                var rest = 255 - overlay[from + 3];
                for (var c = 0; c < 4; c++)
                {
                    result[to + c] = (byte)Math.Min(255, overlay[from + c] + (result[to + c] * rest / 255));
                }
            }
        }

        return result;
    }

    /// <summary>The image list's highest overlay number (<c>INDEXTOOVERLAYMASK</c> holds 1..15).</summary>
    public const int Most = 15;

    /// <summary>
    /// The shortcut arrow's number among the shell's own overlays (1 the share, 2 the link), for a system that
    /// does not answer <c>SHGetIconOverlayIndex(NULL, IDO_SHGIOI_LINK)</c>.
    /// </summary>
    public const int ShellLink = 2;

    /// <summary>
    /// [S-5512] The overlay to compose for an item the shell gave <paramref name="shellOverlay"/> (0: none), where
    /// <paramref name="linkOverlay"/> is the shortcut arrow's number: the shell's overlay unless it is the arrow,
    /// 0 for none or a number out of the image list's range. No overlay is ever made up for an item.
    /// </summary>
    public static int Drawn(int shellOverlay, int linkOverlay)
        => shellOverlay is < 1 or > Most || shellOverlay == linkOverlay ? 0 : shellOverlay;

    /// <summary>
    /// [S-5512] The shortcut arrow's overlay number from what the system answered
    /// (<c>SHGetIconOverlayIndex(NULL, IDO_SHGIOI_LINK)</c>, -1 on failure): its answer when it is an image
    /// list overlay, else the shell's own <see cref="ShellLink"/>.
    /// </summary>
    public static int Link(int asked) => asked is >= 1 and <= Most ? asked : ShellLink;
}
