namespace Themia.Sdk;

/// <summary>
/// [S-5512] Which of the system image list's overlays a desktop item's icon is drawn with, as a pure rule: the
/// host asks the shell for the item's overlay (<c>SHGFI_OVERLAYINDEX</c>, one-based, 0 for none) and composes
/// the one this gives through the image list (<c>INDEXTOOVERLAYMASK</c>).
/// </summary>
public static class DesktopIconOverlay
{
    /// <summary>The image list's highest overlay number (<c>INDEXTOOVERLAYMASK</c> holds 1..15).</summary>
    public const int Most = 15;

    /// <summary>
    /// [S-5512] The overlay to compose for an item the shell gave <paramref name="shellOverlay"/> (0: none), of
    /// <paramref name="kind"/>, where <paramref name="linkOverlay"/> is the shortcut arrow's number: the shell's
    /// overlay, the arrow for a shortcut the shell gave none (one not on disk), and 0 for a number out of range.
    /// </summary>
    public static int Drawn(int shellOverlay, DesktopItemKind kind, int linkOverlay)
    {
        var overlay = shellOverlay == 0 && kind == DesktopItemKind.Shortcut ? linkOverlay : shellOverlay;
        return overlay is < 0 or > Most ? 0 : overlay;
    }
}
