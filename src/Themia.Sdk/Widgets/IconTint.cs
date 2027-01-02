using Themia.Core.Model;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-25015] The one tone file icons are drawn in: a colour and how strongly it takes over from an icon's own colours. Each
/// pixel keeps its brightness and its transparency: from black through <paramref name="Colour"/> to white, so an icon's
/// light and dark and its shape read as before, whatever the colour.
/// </summary>
/// <param name="Colour">The tone.</param>
/// <param name="Strength">0 (the icon as it is) to 1 (the tone alone).</param>
public readonly record struct IconTint(RgbColor Colour, double Strength)
{
    /// <summary>What the strength's slider offers: none at all is no tint.</summary>
    public const double StrengthMin = 0.1;

    public const double StrengthStep = 0.05;

    /// <summary>
    /// [S-25016] The tone <paramref name="own"/> gives a widget's icons: its own colour, none where it is Transparent ("None"),
    /// or the app-wide one it follows. Null: the icons keep their colours.
    /// </summary>
    public static IconTint? Of(FillChoice appWide, FillChoice? own, bool dark)
    {
        var choice = FillChoice.Effective(appWide, own);
        return choice.Kind == FillKind.Colour && FillChoice.ClampOpacity(choice.Opacity) is > 0 and var strength
            && HexColor.TryParse(choice.Colours.Shared(dark), out var r, out var g, out var b)
            ? new IconTint(new RgbColor(r, g, b), strength)
            : null;
    }

    /// <summary>
    /// The picture <paramref name="bgra"/> (premultiplied) in this tone, as new pixels. <paramref name="mark"/>, one byte a pixel,
    /// is where something other than the icon is drawn (a sync engine's mark): those pixels keep their colours.
    /// </summary>
    public byte[] Apply(ReadOnlySpan<byte> bgra, ReadOnlySpan<byte> mark = default)
    {
        if (bgra.Length % 4 != 0 || (!mark.IsEmpty && mark.Length != bgra.Length / 4))
        {
            throw new ArgumentException("the pixels are not whole, or the mark is not one byte for each", nameof(bgra));
        }

        Span<byte> tones = stackalloc byte[256 * 3];
        Tones(tones);
        var strength = (int)Math.Round(Math.Clamp(Strength, 0, 1) * 256);
        var result = bgra.ToArray();
        for (var i = 0; i < result.Length; i += 4)
        {
            var alpha = result[i + 3];
            if (alpha == 0 || (!mark.IsEmpty && mark[i / 4] != 0))
            {
                continue;
            }

            var at = Math.Min(255, Brightness(result[i + 2], result[i + 1], result[i]) * 255 / alpha) * 3;
            for (var channel = 0; channel < 3; channel++)
            {
                var toned = tones[at + channel] * alpha / 255;
                result[i + channel] = (byte)Math.Min(alpha, ((result[i + channel] * (256 - strength)) + (toned * strength) + 128) >> 8);
            }
        }

        return result;
    }

    /// <summary>The tone at each brightness (blue, green, red): black up to the colour at its own brightness, and on to white.</summary>
    private void Tones(Span<byte> tones)
    {
        ReadOnlySpan<byte> colour = [Colour.B, Colour.G, Colour.R];
        var own = Brightness(Colour.R, Colour.G, Colour.B);
        for (var level = 0; level < 256; level++)
        {
            for (var channel = 0; channel < 3; channel++)
            {
                var value = level <= own
                    ? own == 0 ? 0 : colour[channel] * level / (double)own
                    : colour[channel] + ((255 - colour[channel]) * (level - own) / (double)(255 - own));
                tones[(level * 3) + channel] = (byte)Math.Round(Math.Clamp(value, 0, 255));
            }
        }
    }

    /// <summary>How bright a colour looks, 0 to 255 (Rec. 709's weights on the channels as they are stored).</summary>
    public static int Brightness(byte r, byte g, byte b) => ((r * 218) + (g * 732) + (b * 74)) >> 10;

    /// <summary>[S-25017] Where <paramref name="marked"/> differs from the same icon without its mark: the mark's own pixels, one byte each; null where there are none.</summary>
    public static byte[]? MarkOf(ReadOnlySpan<byte> marked, ReadOnlySpan<byte> plain)
    {
        if (marked.Length != plain.Length || marked.SequenceEqual(plain))
        {
            return null;
        }

        var mark = new byte[marked.Length / 4];
        for (var i = 0; i < mark.Length; i++)
        {
            mark[i] = marked.Slice(i * 4, 4).SequenceEqual(plain.Slice(i * 4, 4)) ? (byte)0 : (byte)1;
        }

        return mark;
    }
}
