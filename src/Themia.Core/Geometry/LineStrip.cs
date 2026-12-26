namespace Themia.Core.Geometry;

/// <summary>
/// [S-24302] A set of grid lines as it is drawn without a picture the size of the screen: every upright line is in one strip a
/// pixel high, stretched over the height, and every level line is a strip of its own, laid over it and cut open where an upright
/// line runs. So no pixel is drawn twice, and where two lines cross is no darker spot. A screen's lines as one shape cost a
/// picture of the whole screen on the graphics card for each weight: 33 MB each on a 4K display.
/// </summary>
public static class LineStrip
{
    /// <summary>
    /// The first pixel of a line of <paramref name="widthPx"/> pixels at <paramref name="dip"/>, where
    /// <see cref="GridGeometry.CrispLine"/> centres it.
    /// </summary>
    public static int FirstPixel(double dip, double scale, int widthPx)
    {
        var s = scale > 0 && double.IsFinite(scale) ? scale : 1;
        return (int)Math.Round((GridGeometry.CrispLine(dip, s, widthPx) * s) - (widthPx / 2.0));
    }

    /// <summary>
    /// The pixels of a strip <paramref name="length"/> pixels long that lines of <paramref name="widthPx"/> pixels starting at
    /// <paramref name="starts"/> cover; what of a line lies past either end is left out.
    /// </summary>
    public static bool[] Covered(int length, IEnumerable<int> starts, int widthPx)
    {
        ArgumentNullException.ThrowIfNull(starts);
        var covered = new bool[Math.Max(0, length)];
        foreach (var start in starts)
        {
            for (var at = Math.Max(0, start); at < Math.Min(covered.Length, start + widthPx); at++)
            {
                covered[at] = true;
            }
        }

        return covered;
    }

    /// <summary>
    /// The strip as premultiplied BGRA pixels of the colour <paramref name="a"/>, <paramref name="r"/>, <paramref name="g"/>,
    /// <paramref name="b"/>: where <paramref name="covered"/> is <paramref name="where"/>, clear elsewhere.
    /// </summary>
    public static byte[] Pixels(bool[] covered, bool where, byte a, byte r, byte g, byte b)
    {
        ArgumentNullException.ThrowIfNull(covered);
        static byte Times(byte colour, byte alpha) => (byte)(((colour * alpha) + 127) / 255);
        var pixels = new byte[covered.Length * 4];
        for (var i = 0; i < covered.Length; i++)
        {
            if (covered[i] == where)
            {
                pixels[i * 4] = Times(b, a);
                pixels[(i * 4) + 1] = Times(g, a);
                pixels[(i * 4) + 2] = Times(r, a);
                pixels[(i * 4) + 3] = a;
            }
        }

        return pixels;
    }
}
