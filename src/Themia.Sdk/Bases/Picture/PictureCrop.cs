using Themia.Sdk.Items;

namespace Themia.Sdk.Bases.Picture;

/// <summary>[S-21340] Which part of a picture a box shows when the picture fills it. Pure.</summary>
public static class PictureCrop
{
    /// <summary>Where the middle of the kept band stands down the picture: above its own middle, so a horizon and a head stay in it.</summary>
    public const double Middle = 0.4;

    /// <summary>
    /// The whole picture's box about a box of <paramref name="width"/> by <paramref name="height"/> it fills: centred across; down it, the
    /// kept band's middle at <see cref="Middle"/> of the picture as far as the picture reaches. <paramref name="aspect"/> is its width over its height.
    /// </summary>
    public static GraphBox Of(double width, double height, double aspect)
    {
        if (!(width > 0) || !(height > 0) || !(aspect > 0) || !double.IsFinite(aspect))
        {
            return new GraphBox(0, 0, Math.Max(0, width), Math.Max(0, height));
        }

        var whole = Math.Max(height, width / aspect);
        var across = Math.Max(width, whole * aspect);
        var top = Math.Clamp((whole * Middle) - (height / 2), 0, whole - height);
        return new GraphBox((width - across) / 2, -top, across, whole);
    }
}

/// <summary>[S-21341] The plate of buttons over a picture's lower corner. Pure.</summary>
public static class PicturePlates
{
    /// <summary>From this width every button stands on it; in a narrower card the main one alone.</summary>
    public const double AllFrom = 160;

    /// <summary>The least side of a card a plate stands in.</summary>
    private const double From = 30;

    /// <summary>
    /// How many of <paramref name="buttons"/> stand on the plate of a card this size: all, the main one, or none. A plate never covers more
    /// than a third of its picture, in a strip the 16 : 9 at its start.
    /// </summary>
    public static int Holds(double width, double height, int buttons)
    {
        if (buttons <= 0 || Math.Min(width, height) < From)
        {
            return 0;
        }

        var picture = Math.Min(width, height * 16 / 9) * height;
        bool Fits(int count) => count * Kit.FamilyShape.LineButton * Kit.FamilyShape.LineButton * 3 <= picture;
        return width >= AllFrom && Fits(buttons) ? buttons : Fits(1) ? 1 : 0;
    }

    /// <summary>The plate's distance from the card's edge on an axis <paramref name="length"/> long: 8, less where the card is hardly higher than the plate.</summary>
    public static double Off(double length)
        => Math.Clamp(Math.Floor((length - Kit.FamilyShape.LineButton) / 2), 0, Kit.FamilySpace.S2);
}
