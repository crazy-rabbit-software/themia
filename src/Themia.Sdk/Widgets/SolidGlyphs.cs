using Themia.App.Shell;

namespace Themia.Sdk;

/// <summary>
/// [S-24023] What a drive and a device are, as solid shapes on a square of 24: on a live tile a thing is told by its outline, and the icon font's
/// thin lines are all alike at that size. Path data, its holes by the even-odd rule. A glyph that has none is the font's.
/// </summary>
public static class SolidGlyphs
{
    /// <summary>The square the shapes are drawn on.</summary>
    public const double Box = 24;

    private static readonly Dictionary<string, string> Shapes = new(StringComparer.Ordinal)
    {
        // A drive: its lid, and its front with the light.
        [Glyphs.Eject] = "M12,4L21,14.5H3zM3,17.4h18v3H3z",
        [Glyphs.ChargingBolt] = "M14,2L5,13.6h5.6L9.4,22L19,9.8h-6z",
        [Glyphs.Disk] = "M6.6,4h10.8a2,2 0 0 1 1.9,1.4l2.1,6.6h-18.8l2.1,-6.6a2,2 0 0 1 1.9,-1.4zM4,13.5h16a2,2 0 0 1 2,2v2.5a2,2 0 0 1 -2,2h-16a2,2 0 0 1 -2,-2v-2.5a2,2 0 0 1 2,-2zM17.6,15.35a1.4,1.4 0 1 0 0.01,0z",
        [Glyphs.Usb] = "M8.5,1.5h7a0.8,0.8 0 0 1 0.8,0.8v5.2h-8.6v-5.2a0.8,0.8 0 0 1 0.8,-0.8zM9.7,3.6v1.8h1.6v-1.8zM12.7,3.6v1.8h1.6v-1.8zM7.6,9h8.8a1.6,1.6 0 0 1 1.6,1.6v9.4a2.5,2.5 0 0 1 -2.5,2.5h-7a2.5,2.5 0 0 1 -2.5,-2.5v-9.4a1.6,1.6 0 0 1 1.6,-1.6z",
        [Glyphs.NetworkDrive] = "M4.5,2.5h15a2,2 0 0 1 2,2v5a2,2 0 0 1 -2,2h-15a2,2 0 0 1 -2,-2v-5a2,2 0 0 1 2,-2zM17.4,5.7a1.3,1.3 0 1 0 0.01,0zM11,13h2v2.6a3.2,3.2 0 0 1 2,1.9h6v2h-6a3.2,3.2 0 0 1 -6,0h-6v-2h6a3.2,3.2 0 0 1 2,-1.9z",
        [Glyphs.Disc] = "M12,2a10,10 0 1 0 0.01,0zM12,8.8a3.2,3.2 0 1 0 0.01,0zM12,10.7a1.3,1.3 0 1 0 0.01,0z",
        [Glyphs.Headphone] = "M2.5,13.5a9.5,9.5 0 0 1 19,0v5.7a2.3,2.3 0 0 1 -2.3,2.3h-1.4a2.3,2.3 0 0 1 -2.3,-2.3v-4.4a2.3,2.3 0 0 1 2.3,-2.3h1.4c0.1,0 0.2,0 0.3,0a7.5,7.5 0 0 0 -15,0c0.1,0 0.2,0 0.3,0h1.4a2.3,2.3 0 0 1 2.3,2.3v4.4a2.3,2.3 0 0 1 -2.3,2.3h-1.4a2.3,2.3 0 0 1 -2.3,-2.3z",
        [Glyphs.Mouse] = "M12,1.5a6.5,6.5 0 0 1 6.5,6.5v8a6.5,6.5 0 0 1 -13,0v-8a6.5,6.5 0 0 1 6.5,-6.5zM12,5a1.1,1.1 0 0 0 -1.1,1.1v2.8a1.1,1.1 0 0 0 2.2,0v-2.8a1.1,1.1 0 0 0 -1.1,-1.1z",
        [Glyphs.Keyboard] = "M3.5,5h17a2.3,2.3 0 0 1 2.3,2.3v9.4a2.3,2.3 0 0 1 -2.3,2.3h-17a2.3,2.3 0 0 1 -2.3,-2.3v-9.4a2.3,2.3 0 0 1 2.3,-2.3z"
            + "M4.4,8v2h2v-2zM8.8,8v2h2v-2zM13.2,8v2h2v-2zM17.6,8v2h2v-2zM4.4,13.8v2h2v-2zM8.2,13.8v2h7.6v-2zM17.6,13.8v2h2v-2z",
        [Glyphs.Phone] = "M8.2,1.5h7.6a2.4,2.4 0 0 1 2.4,2.4v16.2a2.4,2.4 0 0 1 -2.4,2.4h-7.6a2.4,2.4 0 0 1 -2.4,-2.4v-16.2a2.4,2.4 0 0 1 2.4,-2.4zM10.2,18.6v1.5h3.6v-1.5z",
        [Glyphs.Game] = "M7.6,5.2h8.8a5.6,5.6 0 0 1 5.5,4.6l1,5.6a3.2,3.2 0 0 1 -5.6,2.6l-1.9,-2.4h-6.8l-1.9,2.4a3.2,3.2 0 0 1 -5.6,-2.6l1,-5.6a5.6,5.6 0 0 1 5.5,-4.6z"
            + "M7.1,7.9v1.6h-1.6v1.7h1.6v1.6h1.7v-1.6h1.6v-1.7h-1.6v-1.6zM15.2,10.5a1.15,1.15 0 1 0 0.01,0zM17.9,7.9a1.15,1.15 0 1 0 0.01,0z",
        [Glyphs.Pen] = "M17.3,2.2a2.4,2.4 0 0 1 3.4,0l1.1,1.1a2.4,2.4 0 0 1 0,3.4l-1.6,1.6l-4.5,-4.5zM14.6,4.9l4.5,4.5l-10.9,10.9a2,2 0 0 1 -0.9,0.5l-4.3,1.1a0.7,0.7 0 0 1 -0.9,-0.9l1.1,-4.3a2,2 0 0 1 0.5,-0.9z",
        // A stopwatch: the icon font has one glyph for a watch and a timer.
        [Glyphs.Watch] = "M9.4,1.2h5.2v2h-1.5v1.35a8.9,8.9 0 0 1 4.6,1.95l1.1,-1.1l1.5,1.5l-1.1,1.1a8.9,8.9 0 1 1 -8.3,-3.45v-1.35h-1.5zM11,8.4v5.6h4.4v-2h-2.4v-3.6z",
        [Glyphs.Devices] = "M3.4,4h13.2a2,2 0 0 1 2,2v1.5h-2.3a2.4,2.4 0 0 0 -2.4,2.4v5.1h-10.5a2,2 0 0 1 -2,-2v-7a2,2 0 0 1 2,-2zM5.5,16.5h8.4v2.5h-8.4zM16.8,9h4a1.8,1.8 0 0 1 1.8,1.8v7.4a1.8,1.8 0 0 1 -1.8,1.8h-4a1.8,1.8 0 0 1 -1.8,-1.8v-7.4a1.8,1.8 0 0 1 1.8,-1.8z",
        // A socket, its tongue up.
        [Glyphs.Ethernet] = "M4.5,2.5h15a2,2 0 0 1 2,2v15a2,2 0 0 1 -2,2h-15a2,2 0 0 1 -2,-2v-15a2,2 0 0 1 2,-2zM10,6v2.6h-3.5v8.9h11v-8.9h-3.5v-2.6zM8.4,13.6h1.4v3.9h-1.4zM11.3,13.6h1.4v3.9h-1.4zM14.2,13.6h1.4v3.9h-1.4z",
        [Glyphs.Signal] = "M3.2,16h2a0.8,0.8 0 0 1 0.8,0.8v3.4a0.8,0.8 0 0 1 -0.8,0.8h-2a0.8,0.8 0 0 1 -0.8,-0.8v-3.4a0.8,0.8 0 0 1 0.8,-0.8zM8.4,12h2a0.8,0.8 0 0 1 0.8,0.8v7.4a0.8,0.8 0 0 1 -0.8,0.8h-2a0.8,0.8 0 0 1 -0.8,-0.8v-7.4a0.8,0.8 0 0 1 0.8,-0.8z"
            + "M13.6,7.5h2a0.8,0.8 0 0 1 0.8,0.8v11.9a0.8,0.8 0 0 1 -0.8,0.8h-2a0.8,0.8 0 0 1 -0.8,-0.8v-11.9a0.8,0.8 0 0 1 0.8,-0.8zM18.8,3h2a0.8,0.8 0 0 1 0.8,0.8v16.4a0.8,0.8 0 0 1 -0.8,0.8h-2a0.8,0.8 0 0 1 -0.8,-0.8v-16.4a0.8,0.8 0 0 1 0.8,-0.8z",
        // Computers on one line: any other network, a VPN's among them.
        [Glyphs.Network] = "M9.2,2.5h5.6a1.5,1.5 0 0 1 1.5,1.5v3.8a1.5,1.5 0 0 1 -1.5,1.5h-1.8v2h5.2a1.6,1.6 0 0 1 1.6,1.6v1.8h1a1.5,1.5 0 0 1 1.5,1.5v3.8a1.5,1.5 0 0 1 -1.5,1.5h-4.6a1.5,1.5 0 0 1 -1.5,-1.5v-3.8a1.5,1.5 0 0 1 1.5,-1.5h1.6v-1.4h-11.6v1.4h1.6a1.5,1.5 0 0 1 1.5,1.5v3.8a1.5,1.5 0 0 1 -1.5,1.5h-4.6a1.5,1.5 0 0 1 -1.5,-1.5v-3.8a1.5,1.5 0 0 1 1.5,-1.5h1v-1.8a1.6,1.6 0 0 1 1.6,-1.6h5.2v-2h-1.8a1.5,1.5 0 0 1 -1.5,-1.5v-3.8a1.5,1.5 0 0 1 1.5,-1.5z",
        // The waves of a radio network, its point under them.
        [Glyphs.Wifi] = "M12,3.5c4.3,0 8.2,1.7 11,4.5l-2.1,2.1c-2.3,-2.3 -5.4,-3.6 -8.9,-3.6s-6.6,1.3 -8.9,3.6l-2.1,-2.1c2.8,-2.8 6.7,-4.5 11,-4.5zM12,9.3c2.7,0 5.1,1.1 6.9,2.8l-2.1,2.1c-1.2,-1.2 -2.9,-1.9 -4.8,-1.9s-3.6,0.7 -4.8,1.9l-2.1,-2.1c1.8,-1.7 4.2,-2.8 6.9,-2.8zM12,15.3a2.6,2.6 0 1 1 -0.01,0z",
    };

    /// <summary>The shape of <paramref name="glyph"/> as path data; null: the icon font draws it.</summary>
    public static string? Of(string glyph) => Shapes.GetValueOrDefault(glyph);
}
