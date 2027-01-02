using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-21776] A glyph on no card, straight over the wallpaper: drawn as the names there are (<see cref="WallpaperLabel"/>), the
/// ink over the same glyph in <see cref="ColourRole.OnWallpaperShadow"/> cast <see cref="FamilyShape.TextShadowOffset"/> down
/// and to the right, so a white one reads on a light wallpaper. Two glyphs, not a composition shadow, so a render shows it.
/// </summary>
public sealed partial class WallpaperGlyph : Grid
{
    private readonly FontIcon _shadow;
    private readonly FontIcon _ink;
    private readonly ColourRole _role;

    /// <param name="role">Its ink on the wallpaper: the names' own, or a state's (a refused target's), which any ground keeps.</param>
    public WallpaperGlyph(string glyph, double size, ColourRole role = ColourRole.OnWallpaper)
    {
        _role = role;
        _shadow = ShadowOf(glyph, size, ColourRole.OnWallpaperShadow);
        _ink = Family.Glyph(glyph, size, role);
        Children.Add(_shadow);
        Children.Add(_ink);
    }

    /// <summary>The glyph's shadow alone, in <paramref name="role"/>, to stand in the glyph's own box behind it.</summary>
    internal static FontIcon ShadowOf(string glyph, double size, ColourRole role)
    {
        var shadow = Family.Glyph(glyph, size, role);
        shadow.RenderTransform = new TranslateTransform { X = FamilyShape.TextShadowOffset, Y = FamilyShape.TextShadowOffset };
        shadow.IsHitTestVisible = false;
        Canvas.SetZIndex(shadow, -1);
        return shadow;
    }

    /// <summary>[S-21750] The glyph on another ground than the wallpaper: in the ground's own words' brush, with no shadow; null draws it on the wallpaper again.</summary>
    public void Ground(Brush? words)
    {
        _shadow.Visibility = words is null ? Visibility.Visible : Visibility.Collapsed;
        if (_role == ColourRole.OnWallpaper)
        {
            _ink.Foreground = words ?? Family.Brush(ColourRole.OnWallpaper);
        }
    }
}
